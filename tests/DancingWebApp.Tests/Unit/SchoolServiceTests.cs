using DancingWebApp.Data;
using DancingWebApp.Data.Enums;
using DancingWebApp.Services;
using DancingWebApp.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Tests.Unit;

public class SchoolServiceTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task CanManageSchool_AdministratorManagesEveryExistingSchool()
    {
        var data = await SeedAsync();
        var service = CreateService();

        Assert.True(await service.CanManageSchoolAsync(Principals.Administrator(), data.Latino.Id));
        Assert.True(await service.CanManageSchoolAsync(Principals.Administrator(), data.Urban.Id));
        Assert.False(await service.CanManageSchoolAsync(Principals.Administrator(), 999));
    }

    [Fact]
    public async Task CanManageSchool_ManagerManagesOnlyOwnSchools()
    {
        var data = await SeedAsync();
        var maria = Principals.For(data.ManagerMaria.Id, AppRoles.SchoolManager);
        var service = CreateService();

        Assert.True(await service.CanManageSchoolAsync(maria, data.Latino.Id));
        Assert.False(await service.CanManageSchoolAsync(maria, data.Urban.Id));
    }

    [Fact]
    public async Task CanManageSchool_RequiresManagerRole()
    {
        var data = await SeedAsync();
        // Същият потребител, но вече с роля „Курсист“ (напр. след смяна на ролята от администратор).
        var demoted = Principals.For(data.ManagerMaria.Id, AppRoles.Student);

        Assert.False(await CreateService().CanManageSchoolAsync(demoted, data.Latino.Id));
        Assert.Empty((await CreateService().GetManagedSchoolIdsAsync(demoted))!);
    }

    [Fact]
    public async Task GetManagedSchoolIds_IsNullForAdministratorAndOwnSchoolsForManager()
    {
        var data = await SeedAsync();
        var service = CreateService();

        Assert.Null(await service.GetManagedSchoolIdsAsync(Principals.Administrator()));
        Assert.Equal([data.Urban.Id],
            await service.GetManagedSchoolIdsAsync(Principals.For(data.ManagerGeorgi.Id, AppRoles.SchoolManager)));
    }

    [Fact]
    public async Task GetManagedSchools_CountsCoursesInstructorsAndRequests()
    {
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            var salsa = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса");
            await TestData.AddCourseAsync(db, data.Latino, data.Desislava, TestData.Bachata, "Бачата", isActive: false);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, salsa, EnrollmentStatus.Pending);
            await TestData.AddEnrollmentAsync(db, data.StudentElena, salsa, EnrollmentStatus.Approved);
            await TestData.AddEnrollmentAsync(db, data.StudentNikolay, salsa, EnrollmentStatus.Rejected);
        }

        var schools = await CreateService().GetManagedSchoolsAsync(Principals.Administrator());

        var latino = schools.Single(s => s.Name == "Латино Ритъм");
        Assert.Equal(2, schools.Count);
        Assert.Equal(2, latino.CourseCount);
        Assert.Equal(1, latino.ActiveCourseCount);
        Assert.Equal(2, latino.InstructorCount);
        Assert.Equal(1, latino.PendingCount);
        Assert.Equal(1, latino.ApprovedCount);
        Assert.Equal("Мария Петрова", latino.ManagerName);
    }

    [Fact]
    public async Task ValidateCourse_RequiresInstructorFromTheSameSchool()
    {
        var data = await SeedAsync();

        var result = await CreateService().ValidateCourseAsync(data.Latino.Id, data.Alex.Id, TestData.Salsa, 10, null);

        Assert.Equal("Изберете инструктор от тази школа.", result.Error);
    }

    [Fact]
    public async Task ValidateCourse_RequiresExistingStyle()
    {
        var data = await SeedAsync();

        var result = await CreateService().ValidateCourseAsync(data.Latino.Id, data.Carlos.Id, 999, 10, null);

        Assert.Equal("Изберете съществуващ танцов стил.", result.Error);
    }

    [Fact]
    public async Task ValidateCourse_CapacityCannotDropBelowApprovedStudents()
    {
        int courseId, schoolId, instructorId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            var course = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса", capacity: 5);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, course, EnrollmentStatus.Approved);
            await TestData.AddEnrollmentAsync(db, data.StudentElena, course, EnrollmentStatus.Approved);
            await TestData.AddEnrollmentAsync(db, data.StudentNikolay, course, EnrollmentStatus.Pending);
            (courseId, schoolId, instructorId) = (course.Id, data.Latino.Id, data.Carlos.Id);
        }
        var service = CreateService();

        var tooSmall = await service.ValidateCourseAsync(schoolId, instructorId, TestData.Salsa, 1, courseId);
        var enough = await service.ValidateCourseAsync(schoolId, instructorId, TestData.Salsa, 2, courseId);

        Assert.Equal("В курса вече има 2 одобрени курсисти. Местата не могат да са по-малко.", tooSmall.Error);
        Assert.True(enough.Succeeded);
    }

    [Fact]
    public async Task DeleteInstructor_IsBlockedWhileInstructorHasCourses()
    {
        int carlosId, desislavaId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса");
            (carlosId, desislavaId) = (data.Carlos.Id, data.Desislava.Id);
        }
        var service = CreateService();

        var blocked = await service.DeleteInstructorAsync(carlosId);
        var deleted = await service.DeleteInstructorAsync(desislavaId);

        Assert.False(blocked.Succeeded);
        Assert.StartsWith("Инструкторът води 1 курс(а).", blocked.Error);
        Assert.True(deleted.Succeeded);
        await using var check = database.CreateContext();
        Assert.Equal(2, await check.Instructors.CountAsync());
    }

    [Fact]
    public async Task DeleteStyle_IsBlockedWhileStyleIsUsed()
    {
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса");
        }
        var service = CreateService();

        var used = await service.DeleteStyleAsync(TestData.Salsa);
        var unused = await service.DeleteStyleAsync(TestData.Bachata);

        Assert.Equal("Стилът се използва в 1 курс(а) и не може да бъде изтрит.", used.Error);
        Assert.True(unused.Succeeded);
        Assert.False((await service.DeleteStyleAsync(999)).Succeeded);
    }

    [Fact]
    public async Task DeleteSchool_RemovesCoursesScheduleEnrollmentsAndInstructors()
    {
        int latinoId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            var salsa = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Monday, "19:00", "20:00")]);
            var hipHop = await TestData.AddCourseAsync(db, data.Urban, data.Alex, TestData.HipHop, "Хип-хоп",
                sessions: [(DayOfWeek.Monday, "19:00", "20:00")]);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, salsa, EnrollmentStatus.Approved);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, hipHop, EnrollmentStatus.Approved);
            latinoId = data.Latino.Id;
        }

        var result = await CreateService().DeleteSchoolAsync(latinoId);

        Assert.True(result.Succeeded);
        await using var check = database.CreateContext();
        Assert.Equal(["Urban Moves"], await check.DanceSchools.Select(s => s.Name).ToListAsync());
        Assert.Equal(["Хип-хоп"], await check.Courses.Select(c => c.Title).ToListAsync());
        Assert.Equal(1, await check.CourseSessions.CountAsync());
        Assert.Equal(1, await check.Enrollments.CountAsync());
        Assert.Equal(["Алекс"], await check.Instructors.Select(i => i.FirstName).ToListAsync());
        // Управителят и курсистите остават в системата.
        Assert.Equal(5, await check.Users.CountAsync());
    }

    [Fact]
    public async Task DeleteCourse_RemovesItsScheduleAndEnrollments()
    {
        int courseId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            var course = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Monday, "19:00", "20:00"), (DayOfWeek.Thursday, "19:00", "20:00")]);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, course, EnrollmentStatus.Approved);
            courseId = course.Id;
        }

        Assert.True((await CreateService().DeleteCourseAsync(courseId)).Succeeded);

        await using var check = database.CreateContext();
        Assert.False(await check.Courses.AnyAsync());
        Assert.False(await check.CourseSessions.AnyAsync());
        Assert.False(await check.Enrollments.AnyAsync());
    }

    [Fact]
    public async Task GetSchoolIdOf_ReturnsOwningSchool()
    {
        int courseId, sessionId;
        TestData data;
        await using (var db = database.CreateContext())
        {
            data = await TestData.SeedAsync(db);
            var course = await TestData.AddCourseAsync(db, data.Urban, data.Alex, TestData.HipHop, "Хип-хоп",
                sessions: [(DayOfWeek.Monday, "19:00", "20:00")]);
            (courseId, sessionId) = (course.Id, course.Sessions.Single().Id);
        }
        var service = CreateService();

        Assert.Equal(data.Urban.Id, await service.GetSchoolIdOfCourseAsync(courseId));
        Assert.Equal(data.Urban.Id, await service.GetSchoolIdOfSessionAsync(sessionId));
        Assert.Equal(data.Latino.Id, await service.GetSchoolIdOfInstructorAsync(data.Carlos.Id));
        Assert.Null(await service.GetSchoolIdOfCourseAsync(999));
    }

    private SchoolService CreateService() => new(database.CreateContext());

    private async Task<TestData> SeedAsync()
    {
        await using var db = database.CreateContext();
        return await TestData.SeedAsync(db);
    }
}
