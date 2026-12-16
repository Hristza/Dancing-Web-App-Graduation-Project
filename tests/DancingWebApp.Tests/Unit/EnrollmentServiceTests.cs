using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;
using DancingWebApp.Services;
using DancingWebApp.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace DancingWebApp.Tests.Unit;

public class EnrollmentServiceTests : IDisposable
{
    private readonly TestDatabase database = new();
    private readonly FixedTimeProvider clock = new();

    public void Dispose() => database.Dispose();

    [Fact]
    public async Task Enroll_CreatesPendingRequestWithTrimmedMessage()
    {
        var (data, course) = await SeedCourseAsync(capacity: 5);

        var result = await CreateService().EnrollAsync(data.StudentIvan.Id, course.Id, "  Имам малко опит.  ");

        Assert.True(result.Succeeded);
        var enrollment = await FindAsync(data.StudentIvan, course);
        Assert.Equal(EnrollmentStatus.Pending, enrollment!.Status);
        Assert.Equal("Имам малко опит.", enrollment.Message);
        Assert.Equal(clock.Now.UtcDateTime, enrollment.EnrolledOn);
        Assert.Null(enrollment.StatusChangedOn);
    }

    [Fact]
    public async Task Enroll_StoresEmptyMessageAsNull()
    {
        var (data, course) = await SeedCourseAsync();

        await CreateService().EnrollAsync(data.StudentIvan.Id, course.Id, "   ");

        Assert.Null((await FindAsync(data.StudentIvan, course))!.Message);
    }

    [Fact]
    public async Task Enroll_RejectsTooLongMessage()
    {
        var (data, course) = await SeedCourseAsync();

        var result = await CreateService().EnrollAsync(data.StudentIvan.Id, course.Id, new string('а', 501));

        Assert.False(result.Succeeded);
        Assert.Null(await FindAsync(data.StudentIvan, course));
    }

    [Fact]
    public async Task Enroll_RejectsSecondRequestWhilePending()
    {
        var (data, course) = await SeedCourseAsync();
        var service = CreateService();
        await service.EnrollAsync(data.StudentIvan.Id, course.Id, null);

        var result = await service.EnrollAsync(data.StudentIvan.Id, course.Id, null);

        Assert.False(result.Succeeded);
        Assert.Equal("Вече сте подали заявка за този курс. Изчакайте отговор от школата.", result.Error);
    }

    [Fact]
    public async Task Enroll_RejectsAlreadyApprovedStudent()
    {
        var (data, course) = await SeedCourseAsync();
        await AddEnrollmentAsync(data.StudentIvan, course, EnrollmentStatus.Approved);

        var result = await CreateService().EnrollAsync(data.StudentIvan.Id, course.Id, null);

        Assert.Equal("Вече сте записани в този курс.", result.Error);
    }

    [Fact]
    public async Task Enroll_RejectsInactiveOrMissingCourse()
    {
        var (data, course) = await SeedCourseAsync(isActive: false);
        var service = CreateService();

        var inactive = await service.EnrollAsync(data.StudentIvan.Id, course.Id, null);
        var missing = await service.EnrollAsync(data.StudentIvan.Id, 999, null);

        Assert.Equal("Курсът не съществува или не приема записвания.", inactive.Error);
        Assert.Equal("Курсът не съществува или не приема записвания.", missing.Error);
    }

    [Fact]
    public async Task Enroll_RejectsWhenAllSpotsAreTakenByApprovedStudents()
    {
        var (data, course) = await SeedCourseAsync(capacity: 1);
        await AddEnrollmentAsync(data.StudentElena, course, EnrollmentStatus.Approved);

        var result = await CreateService().EnrollAsync(data.StudentIvan.Id, course.Id, null);

        Assert.Equal("Няма свободни места в този курс.", result.Error);
    }

    [Fact]
    public async Task Enroll_PendingRequestsDoNotTakeSpots()
    {
        var (data, course) = await SeedCourseAsync(capacity: 1);
        await AddEnrollmentAsync(data.StudentElena, course, EnrollmentStatus.Pending);

        var result = await CreateService().EnrollAsync(data.StudentIvan.Id, course.Id, null);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Cancel_MarksRequestAsCancelled()
    {
        var (data, course) = await SeedCourseAsync();
        await AddEnrollmentAsync(data.StudentIvan, course, EnrollmentStatus.Approved);

        var result = await CreateService().CancelAsync(data.StudentIvan.Id, course.Id);

        Assert.True(result.Succeeded);
        var enrollment = await FindAsync(data.StudentIvan, course);
        Assert.Equal(EnrollmentStatus.Cancelled, enrollment!.Status);
        Assert.Equal(clock.Now.UtcDateTime, enrollment.StatusChangedOn);
    }

    [Theory]
    [InlineData(EnrollmentStatus.Rejected)]
    [InlineData(EnrollmentStatus.Cancelled)]
    public async Task Cancel_FailsWithoutActiveRequest(EnrollmentStatus status)
    {
        var (data, course) = await SeedCourseAsync();
        await AddEnrollmentAsync(data.StudentIvan, course, status);
        var service = CreateService();

        Assert.False((await service.CancelAsync(data.StudentIvan.Id, course.Id)).Succeeded);
        Assert.False((await service.CancelAsync(data.StudentElena.Id, course.Id)).Succeeded);
    }

    [Fact]
    public async Task Enroll_AfterCancellationReusesTheSameRecord()
    {
        var (data, course) = await SeedCourseAsync();
        var service = CreateService();
        await service.EnrollAsync(data.StudentIvan.Id, course.Id, "Първа заявка");
        await service.CancelAsync(data.StudentIvan.Id, course.Id);
        clock.Now = clock.Now.AddDays(3);

        var result = await service.EnrollAsync(data.StudentIvan.Id, course.Id, "Втора заявка");

        Assert.True(result.Succeeded);
        await using var check = database.CreateContext();
        var enrollment = await check.Enrollments.SingleAsync();
        Assert.Equal(EnrollmentStatus.Pending, enrollment.Status);
        Assert.Equal("Втора заявка", enrollment.Message);
        Assert.Equal(clock.Now.UtcDateTime, enrollment.EnrolledOn);
        Assert.Null(enrollment.StatusChangedOn);
    }

    [Fact]
    public async Task Approve_ApprovesPendingRequest()
    {
        var (data, course) = await SeedCourseAsync(capacity: 2);
        await AddEnrollmentAsync(data.StudentIvan, course, EnrollmentStatus.Pending);

        var result = await CreateService().ApproveAsync(course.Id, data.StudentIvan.Id);

        Assert.True(result.Succeeded);
        var enrollment = await FindAsync(data.StudentIvan, course);
        Assert.Equal(EnrollmentStatus.Approved, enrollment!.Status);
        Assert.Equal(clock.Now.UtcDateTime, enrollment.StatusChangedOn);
    }

    [Fact]
    public async Task Approve_FailsWhenCourseIsFull()
    {
        var (data, course) = await SeedCourseAsync(capacity: 1);
        await AddEnrollmentAsync(data.StudentElena, course, EnrollmentStatus.Approved);
        await AddEnrollmentAsync(data.StudentIvan, course, EnrollmentStatus.Pending);

        var result = await CreateService().ApproveAsync(course.Id, data.StudentIvan.Id);

        Assert.Equal("Курсът е пълен. Увеличете броя места или откажете заявката.", result.Error);
        Assert.Equal(EnrollmentStatus.Pending, (await FindAsync(data.StudentIvan, course))!.Status);
    }

    [Theory]
    [InlineData(EnrollmentStatus.Approved)]
    [InlineData(EnrollmentStatus.Rejected)]
    [InlineData(EnrollmentStatus.Cancelled)]
    public async Task Approve_WorksOnlyForPendingRequests(EnrollmentStatus status)
    {
        var (data, course) = await SeedCourseAsync();
        await AddEnrollmentAsync(data.StudentIvan, course, status);

        var result = await CreateService().ApproveAsync(course.Id, data.StudentIvan.Id);

        Assert.Equal("Само чакаща заявка може да бъде одобрена.", result.Error);
    }

    [Theory]
    [InlineData(EnrollmentStatus.Pending)]
    [InlineData(EnrollmentStatus.Approved)]
    public async Task Reject_RejectsPendingOrApprovedRequest(EnrollmentStatus status)
    {
        var (data, course) = await SeedCourseAsync();
        await AddEnrollmentAsync(data.StudentIvan, course, status);

        var result = await CreateService().RejectAsync(course.Id, data.StudentIvan.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(EnrollmentStatus.Rejected, (await FindAsync(data.StudentIvan, course))!.Status);
    }

    [Fact]
    public async Task Reject_FailsForCancelledRequest()
    {
        var (data, course) = await SeedCourseAsync();
        await AddEnrollmentAsync(data.StudentIvan, course, EnrollmentStatus.Cancelled);

        var result = await CreateService().RejectAsync(course.Id, data.StudentIvan.Id);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task GetWeeklySchedule_ContainsOnlyApprovedActiveCoursesFromMondayToSunday()
    {
        string studentId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            studentId = data.StudentIvan.Id;
            var salsa = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
                sessions: [(DayOfWeek.Sunday, "11:00", "12:00"), (DayOfWeek.Monday, "19:00", "20:00")]);
            var hipHop = await TestData.AddCourseAsync(db, data.Urban, data.Alex, TestData.HipHop, "Хип-хоп",
                sessions: [(DayOfWeek.Monday, "17:00", "18:00")]);
            var bachata = await TestData.AddCourseAsync(db, data.Latino, data.Desislava, TestData.Bachata, "Бачата",
                sessions: [(DayOfWeek.Tuesday, "19:00", "20:00")]);
            var closed = await TestData.AddCourseAsync(db, data.Latino, data.Desislava, TestData.Bachata, "Закрит",
                isActive: false, sessions: [(DayOfWeek.Wednesday, "19:00", "20:00")]);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, salsa, EnrollmentStatus.Approved);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, hipHop, EnrollmentStatus.Approved);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, bachata, EnrollmentStatus.Pending);
            await TestData.AddEnrollmentAsync(db, data.StudentIvan, closed, EnrollmentStatus.Approved);
        }

        var schedule = await CreateService().GetWeeklyScheduleAsync(studentId);

        Assert.Equal(
            ["Хип-хоп Monday 17:00", "Салса Monday 19:00", "Салса Sunday 11:00"],
            schedule.Select(s => $"{s.CourseTitle} {s.DayOfWeek} {s.StartTime:HH\\:mm}"));
    }

    [Fact]
    public async Task GetRequests_FiltersBySchoolAndStatusAndShowsPendingFirst()
    {
        int latinoId;
        await using (var db = database.CreateContext())
        {
            var data = await TestData.SeedAsync(db);
            latinoId = data.Latino.Id;
            var salsa = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса", capacity: 8);
            var hipHop = await TestData.AddCourseAsync(db, data.Urban, data.Alex, TestData.HipHop, "Хип-хоп");
            db.Enrollments.AddRange(
                new Enrollment { StudentId = data.StudentIvan.Id, CourseId = salsa.Id, Status = EnrollmentStatus.Approved, EnrolledOn = DateTime.UtcNow.AddDays(-9) },
                new Enrollment { StudentId = data.StudentElena.Id, CourseId = salsa.Id, Status = EnrollmentStatus.Pending, EnrolledOn = DateTime.UtcNow.AddDays(-1) },
                new Enrollment { StudentId = data.StudentNikolay.Id, CourseId = salsa.Id, Status = EnrollmentStatus.Pending, EnrolledOn = DateTime.UtcNow.AddDays(-5) },
                new Enrollment { StudentId = data.StudentIvan.Id, CourseId = hipHop.Id, Status = EnrollmentStatus.Pending, EnrolledOn = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        var service = CreateService();

        var all = await service.GetRequestsAsync([latinoId]);
        var pending = await service.GetRequestsAsync([latinoId], EnrollmentStatus.Pending);
        var everything = await service.GetRequestsAsync(null);

        Assert.Equal(["Николай Колев", "Елена Димитрова", "Иван Стоянов"], all.Select(r => r.StudentName));
        Assert.All(all, r => Assert.Equal(1, r.ApprovedCount));
        Assert.All(all, r => Assert.Equal(8, r.Capacity));
        Assert.Equal(2, pending.Count);
        Assert.Equal(4, everything.Count);
    }

    [Fact]
    public async Task GetForStudent_ReturnsCourseDetailsAndStatus()
    {
        var (data, course) = await SeedCourseAsync(price: 45.5m);
        await AddEnrollmentAsync(data.StudentIvan, course, EnrollmentStatus.Pending);

        var items = await CreateService().GetForStudentAsync(data.StudentIvan.Id);
        var status = await CreateService().GetStatusAsync(data.StudentIvan.Id, course.Id);

        var item = Assert.Single(items);
        Assert.Equal("Салса", item.CourseTitle);
        Assert.Equal("Латино Ритъм", item.SchoolName);
        Assert.Equal("Карлос Мендес", item.InstructorName);
        Assert.Equal(45.5m, item.MonthlyPrice);
        Assert.Equal(EnrollmentStatus.Pending, status);
        Assert.Null(await CreateService().GetStatusAsync(data.StudentElena.Id, course.Id));
    }

    [Theory]
    [InlineData("update")]
    [InlineData("busy")]
    public async Task Enroll_ReturnsFailureWhenDatabaseRejectsConcurrentWrite(string kind)
    {
        var (data, course) = await SeedCourseAsync();
        Exception error = kind == "update"
            ? new DbUpdateException("Дублиран ключ.")
            : new SqliteException("database is locked", 5);
        var db = database.CreateContext(new ThrowingSaveInterceptor(error));
        var service = new EnrollmentService(db, clock, NullLogger<EnrollmentService>.Instance);

        var result = await service.EnrollAsync(data.StudentIvan.Id, course.Id, null);

        Assert.False(result.Succeeded);
        Assert.Contains("опитайте отново", result.Error);
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Null(await FindAsync(data.StudentIvan, course));
    }

    [Fact]
    public async Task Approve_ReturnsFailureWhenDatabaseRejectsConcurrentWrite()
    {
        var (data, course) = await SeedCourseAsync();
        await AddEnrollmentAsync(data.StudentIvan, course, EnrollmentStatus.Pending);
        var db = database.CreateContext(new ThrowingSaveInterceptor(new DbUpdateConcurrencyException("Променено.")));
        var service = new EnrollmentService(db, clock, NullLogger<EnrollmentService>.Instance);

        var result = await service.ApproveAsync(course.Id, data.StudentIvan.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(EnrollmentStatus.Pending, (await FindAsync(data.StudentIvan, course))!.Status);
    }

    [Fact]
    public async Task Enroll_DoesNotHideUnrelatedDatabaseErrors()
    {
        var (data, course) = await SeedCourseAsync();
        var db = database.CreateContext(new ThrowingSaveInterceptor(new SqliteException("disk I/O error", 10)));
        var service = new EnrollmentService(db, clock, NullLogger<EnrollmentService>.Instance);

        await Assert.ThrowsAsync<SqliteException>(() => service.EnrollAsync(data.StudentIvan.Id, course.Id, null));
    }

    [Fact]
    public async Task Enroll_RetriesAfterConflictAndSucceeds()
    {
        var (data, course) = await SeedCourseAsync();
        var interceptor = new ThrowingSaveInterceptor(new DbUpdateException("Deadlock."), times: 1);
        var db = database.CreateContext(interceptor);
        var service = new EnrollmentService(db, clock, NullLogger<EnrollmentService>.Instance);

        var result = await service.EnrollAsync(data.StudentIvan.Id, course.Id, "Здравейте!");

        Assert.True(result.Succeeded);
        Assert.Equal(1, interceptor.Thrown);
        Assert.Equal(EnrollmentStatus.Pending, (await FindAsync(data.StudentIvan, course))!.Status);
    }

    // Симулира отказ на базата при запис – както при двоен клик или едновременно одобряване.
    // По подразбиране отказва всеки запис, а с times – само първите няколко.
    private sealed class ThrowingSaveInterceptor(Exception error, int times = int.MaxValue) : SaveChangesInterceptor
    {
        public int Thrown { get; private set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Thrown < times)
            {
                Thrown++;
                throw error;
            }
            return ValueTask.FromResult(result);
        }
    }

    private EnrollmentService CreateService() => new(database.CreateContext(), clock, NullLogger<EnrollmentService>.Instance);

    private async Task<(TestData Data, Course Course)> SeedCourseAsync(
        int capacity = 10, bool isActive = true, decimal price = 50m)
    {
        await using var db = database.CreateContext();
        var data = await TestData.SeedAsync(db);
        var course = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса",
            capacity: capacity, price: price, isActive: isActive);
        return (data, course);
    }

    private async Task AddEnrollmentAsync(ApplicationUser student, Course course, EnrollmentStatus status)
    {
        await using var db = database.CreateContext();
        db.Enrollments.Add(new Enrollment
        {
            StudentId = student.Id,
            CourseId = course.Id,
            Status = status,
            EnrolledOn = DateTime.UtcNow.AddDays(-2)
        });
        await db.SaveChangesAsync();
    }

    private async Task<Enrollment?> FindAsync(ApplicationUser student, Course course)
    {
        await using var db = database.CreateContext();
        return await db.Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(e => e.StudentId == student.Id && e.CourseId == course.Id);
    }
}
