using DancingWebApp.Services;
using DancingWebApp.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Tests.Unit;

public class ScheduleServiceTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Theory]
    [InlineData("19:00", "20:30", true, null)]
    [InlineData("19:00", "19:30", true, null)]
    [InlineData("10:00", "14:00", true, null)]
    [InlineData("19:00", "19:00", false, "Краят на занятието трябва да е след началото.")]
    [InlineData("20:00", "19:00", false, "Краят на занятието трябва да е след началото.")]
    [InlineData("19:00", "19:29", false, "Занятието трябва да продължава поне 30 минути.")]
    [InlineData("10:00", "14:01", false, "Занятието може да продължава най-много 4 часа.")]
    public void ValidateTimes_ChecksOrderAndDuration(string start, string end, bool expected, string? error)
    {
        var result = ScheduleService.ValidateTimes(TimeOnly.Parse(start), TimeOnly.Parse(end));

        Assert.Equal(expected, result.Succeeded);
        Assert.Equal(error, result.Error);
    }

    [Theory]
    [InlineData("19:00", "20:00", "20:00", "21:00", false)] // едното свършва, когато другото започва
    [InlineData("18:00", "19:00", "20:00", "21:00", false)]
    [InlineData("19:00", "20:30", "20:00", "21:00", true)]
    [InlineData("19:00", "21:00", "19:30", "20:00", true)] // едното е изцяло в другото
    [InlineData("19:00", "20:00", "19:00", "20:00", true)]
    public void Overlaps_DetectsIntersectingIntervals(string startA, string endA, string startB, string endB, bool expected)
    {
        var a = (TimeOnly.Parse(startA), TimeOnly.Parse(endA));
        var b = (TimeOnly.Parse(startB), TimeOnly.Parse(endB));

        Assert.Equal(expected, ScheduleService.Overlaps(a.Item1, a.Item2, b.Item1, b.Item2));
        Assert.Equal(expected, ScheduleService.Overlaps(b.Item1, b.Item2, a.Item1, a.Item2));
    }

    [Fact]
    public async Task AddSession_SavesSessionWhenTimeIsFree()
    {
        int courseId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            courseId = (await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Monday, "19:00", "20:30")])).Id;
        }

        var result = await CreateService().AddSessionAsync(courseId, DayOfWeek.Monday, new(20, 30), new(22, 0));

        Assert.True(result.Succeeded);
        await using var check = database.CreateContext();
        Assert.Equal(2, await check.CourseSessions.CountAsync(s => s.CourseId == courseId));
    }

    [Fact]
    public async Task AddSession_RejectsOverlapWithSessionOfSameCourse()
    {
        int courseId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            courseId = (await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Monday, "19:00", "20:30")])).Id;
        }

        var result = await CreateService().AddSessionAsync(courseId, DayOfWeek.Monday, new(20, 0), new(21, 0));

        Assert.False(result.Succeeded);
        Assert.Equal("Занятието се застъпва с друго занятие на курса (понеделник, 19:00 – 20:30).", result.Error);
    }

    [Fact]
    public async Task AddSession_RejectsInstructorTeachingAnotherCourseAtSameTime()
    {
        int courseId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса – напреднали",
                sessions: [(DayOfWeek.Wednesday, "20:00", "21:30")]);
            courseId = (await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса за начинаещи")).Id;
        }

        var result = await CreateService().AddSessionAsync(courseId, DayOfWeek.Wednesday, new(21, 0), new(22, 0));

        Assert.False(result.Succeeded);
        Assert.Equal("Инструкторът вече води „Салса – напреднали“ по това време (сряда, 20:00 – 21:30).", result.Error);
    }

    [Fact]
    public async Task AddSession_IgnoresInactiveCoursesOfInstructorAndOtherInstructors()
    {
        int courseId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Стар курс", isActive: false,
                sessions: [(DayOfWeek.Friday, "19:00", "20:00")]);
            await TestData.AddCourseAsync(db, data.Latino, data.Desislava, TestData.Bachata, "Бачата",
                sessions: [(DayOfWeek.Friday, "19:00", "20:00")]);
            courseId = (await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса")).Id;
        }

        var result = await CreateService().AddSessionAsync(courseId, DayOfWeek.Friday, new(19, 0), new(20, 0));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task AddSession_AllowsSameTimeOnAnotherDay()
    {
        int courseId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            courseId = (await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Monday, "19:00", "20:30")])).Id;
        }

        var result = await CreateService().AddSessionAsync(courseId, DayOfWeek.Thursday, new(19, 0), new(20, 30));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task AddSession_FailsForInvalidTimesOrMissingCourse()
    {
        await using (var db = database.CreateContext())
        {
            await TestData.SeedAsync(db);
        }
        var service = CreateService();

        var tooShort = await service.AddSessionAsync(1, DayOfWeek.Monday, new(19, 0), new(19, 15));
        var missing = await service.AddSessionAsync(999, DayOfWeek.Monday, new(19, 0), new(20, 0));

        Assert.False(tooShort.Succeeded);
        Assert.False(missing.Succeeded);
        Assert.Equal("Курсът не съществува.", missing.Error);
    }

    [Fact]
    public async Task DeleteSession_RemovesExistingSession()
    {
        int sessionId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            var course = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Monday, "19:00", "20:30")]);
            sessionId = course.Sessions.Single().Id;
        }
        var service = CreateService();

        Assert.True((await service.DeleteSessionAsync(sessionId)).Succeeded);
        Assert.False((await service.DeleteSessionAsync(sessionId)).Succeeded);

        await using var check = database.CreateContext();
        Assert.False(await check.CourseSessions.AnyAsync());
    }

    [Fact]
    public async Task CheckInstructorAvailability_FindsConflictWithNewInstructorsCourses()
    {
        int bachataId, freeInstructorId, busyInstructorId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Tuesday, "19:00", "20:30")]);
            bachataId = (await TestData.AddCourseAsync(db, data.Latino, data.Desislava, TestData.Bachata, "Бачата",
                sessions: [(DayOfWeek.Tuesday, "20:00", "21:00"), (DayOfWeek.Thursday, "20:00", "21:00")])).Id;
            busyInstructorId = data.Carlos.Id;
            freeInstructorId = data.Desislava.Id;
        }
        var service = CreateService();

        var busy = await service.CheckInstructorAvailabilityAsync(busyInstructorId, bachataId);
        var free = await service.CheckInstructorAvailabilityAsync(freeInstructorId, bachataId);

        Assert.False(busy.Succeeded);
        Assert.Contains("„Салса“", busy.Error);
        Assert.Contains("вторник, 19:00 – 20:30", busy.Error);
        Assert.True(free.Succeeded);
    }

    private ScheduleService CreateService() => new(database.CreateContext());
}
