using System.Net;
using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Tests.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DancingWebApp.Tests.Integration;

// Управление на курсове и график от управител и на потребители от администратор.
public class ManagementTests(DanceHubFactory factory) : IClassFixture<DanceHubFactory>
{
    [Fact]
    public async Task Manager_CreatesCourseAndAddsSchedule()
    {
        var manager = factory.CreateBrowser();
        await manager.LoginAsAsync(DemoAccount.Manager);
        var (schoolId, instructorId) = await FirstInstructorOfSchoolAsync("Латино Ритъм");

        var create = await manager.SubmitFormAsync("/Manage/Courses/Create", new Dictionary<string, string>
        {
            ["SchoolId"] = schoolId.ToString(),
            ["Title"] = "Салса стайлинг за дами",
            ["Description"] = "Техника, стил и движения на ръцете в салсата.",
            ["DanceStyleId"] = "1",
            ["InstructorId"] = instructorId.ToString(),
            ["Level"] = "Intermediate",
            ["MonthlyPrice"] = "49,50",
            ["Capacity"] = "12",
            ["IsActive"] = "true"
        });

        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        var schedulePath = create.RedirectPath()!;
        Assert.StartsWith("/Manage/Courses/Schedule/", schedulePath);
        var courseId = int.Parse(schedulePath.Split('/').Last());

        var addSession = await manager.SubmitFormAsync(schedulePath, new Dictionary<string, string>
        {
            ["NewSession.DayOfWeek"] = "Saturday",
            ["NewSession.StartTime"] = "11:00",
            ["NewSession.EndTime"] = "12:30"
        }, $"/Manage/Courses/AddSession/{courseId}");
        Assert.Equal(HttpStatusCode.Redirect, addSession.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var course = await db.Courses.Include(c => c.Sessions).SingleAsync(c => c.Id == courseId);
        Assert.Equal(49.50m, course.MonthlyPrice);
        var session = Assert.Single(course.Sessions);
        Assert.Equal(DayOfWeek.Saturday, session.DayOfWeek);
        Assert.Equal(new TimeOnly(11, 0), session.StartTime);
    }

    [Fact]
    public async Task Manager_SeesValidationErrorsInBulgarian()
    {
        var manager = factory.CreateBrowser();
        await manager.LoginAsAsync(DemoAccount.Manager);

        var response = await manager.SubmitFormAsync("/Manage/Courses/Create", new Dictionary<string, string>
        {
            ["Title"] = "",
            ["MonthlyPrice"] = "много"
        });
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Стойността „много“ не е валидно число.", html);
    }

    [Fact]
    public async Task Manager_CannotAddOverlappingSession()
    {
        var manager = factory.CreateBrowser();
        await manager.LoginAsAsync(DemoAccount.Manager);
        var (day, start) = await FirstSessionOfCourseAsync(1);

        var response = await manager.SubmitFormAsync("/Manage/Courses/Schedule/1", new Dictionary<string, string>
        {
            ["NewSession.DayOfWeek"] = day.ToString(),
            ["NewSession.StartTime"] = start.ToString("HH:mm"),
            ["NewSession.EndTime"] = start.AddHours(1).ToString("HH:mm")
        }, "/Manage/Courses/AddSession/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Занятието се застъпва с друго занятие на курса", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Administrator_BlocksUserAndUserCannotLogIn()
    {
        var admin = factory.CreateBrowser();
        await admin.LoginAsAsync(DemoAccount.Admin);
        var elenaId = await UserIdAsync("elena.dimitrova@example.com");

        var block = await admin.SubmitFormAsync("/Admin/Users", new Dictionary<string, string>(), $"/Admin/Users/Lock/{elenaId}");
        var login = await factory.CreateBrowser().LoginAsync("elena.dimitrova@example.com", "Student123!");

        Assert.Equal(HttpStatusCode.Redirect, block.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Contains("Профилът е блокиран от администратор.", await login.Content.ReadAsStringAsync());

        await admin.SubmitFormAsync("/Admin/Users", new Dictionary<string, string>(), $"/Admin/Users/Unlock/{elenaId}");
        var loginAgain = await factory.CreateBrowser().LoginAsync("elena.dimitrova@example.com", "Student123!");
        Assert.Equal(HttpStatusCode.Redirect, loginAgain.StatusCode);
    }

    [Fact]
    public async Task Administrator_CannotRemoveManagerRoleWhileManagerHasSchools()
    {
        var admin = factory.CreateBrowser();
        await admin.LoginAsAsync(DemoAccount.Admin);
        var mariaId = await UserIdAsync(DemoAccount.Manager.Email);

        await admin.SubmitFormAsync("/Admin/Users", new Dictionary<string, string> { ["role"] = AppRoles.Student },
            $"/Admin/Users/ChangeRole/{mariaId}");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roles = await db.UserRoles.Where(ur => ur.UserId == mariaId)
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name)
            .ToListAsync();
        Assert.Equal([AppRoles.SchoolManager], roles);
    }

    [Fact]
    public async Task Manager_CanReassignInactiveCourseToBusyInstructorButNotActivateIt()
    {
        var manager = factory.CreateBrowser();
        await manager.LoginAsAsync(DemoAccount.Manager);
        var (inactiveCourseId, busyInstructorId) = await CreateInstructorConflictAsync();
        Dictionary<string, string> Form(bool isActive) => new()
        {
            ["Title"] = "Ча-ча-ча (пауза)",
            ["Description"] = "Курсът е временно спрян.",
            ["DanceStyleId"] = "1",
            ["InstructorId"] = busyInstructorId.ToString(),
            ["Level"] = "Beginner",
            ["MonthlyPrice"] = "40",
            ["Capacity"] = "10",
            ["IsActive"] = isActive ? "true" : "false"
        };

        // Неактивният курс не е в графика – смяната на инструктора се запазва.
        var saveInactive = await manager.SubmitFormAsync($"/Manage/Courses/Edit/{inactiveCourseId}", Form(isActive: false));
        // Активиране би създало застъпване в графика на инструктора – отказва се.
        var activate = await manager.SubmitFormAsync($"/Manage/Courses/Edit/{inactiveCourseId}", Form(isActive: true));

        Assert.Equal(HttpStatusCode.Redirect, saveInactive.StatusCode);
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);
        Assert.Contains("Инструкторът вече води", await activate.Content.ReadAsStringAsync());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var course = await db.Courses.SingleAsync(c => c.Id == inactiveCourseId);
        Assert.Equal(busyInstructorId, course.InstructorId);
        Assert.False(course.IsActive);
    }

    [Fact]
    public async Task Administrator_SeesPlaceholderForUserWithoutRole()
    {
        const string email = "no.role@example.com";
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var created = await users.CreateAsync(new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = "Без",
                LastName = "Роля"
            }, "NoRole123!");
            Assert.True(created.Succeeded);
        }
        var admin = factory.CreateBrowser();
        await admin.LoginAsAsync(DemoAccount.Admin);

        var html = await admin.GetStringAsync("/Admin/Users?search=no.role");
        var userId = await UserIdAsync(email);
        var start = html.IndexOf($"<select id=\"role-{userId}\"", StringComparison.Ordinal);
        var roleSelect = html[start..html.IndexOf("</select>", start, StringComparison.Ordinal)];

        Assert.Contains("<option value=\"\" selected disabled>— без роля —</option>", roleSelect);
        Assert.DoesNotContain("selected=\"selected\"", roleSelect);
    }

    private async Task<(int SchoolId, int InstructorId)> FirstInstructorOfSchoolAsync(string schoolName)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var instructor = await db.Instructors.Where(i => i.DanceSchool.Name == schoolName).OrderBy(i => i.Id).FirstAsync();
        return (instructor.DanceSchoolId, instructor.Id);
    }

    private async Task<(DayOfWeek Day, TimeOnly Start)> FirstSessionOfCourseAsync(int courseId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var session = await db.CourseSessions.Where(s => s.CourseId == courseId).OrderBy(s => s.Id).FirstAsync();
        return (session.DayOfWeek, session.StartTime);
    }

    // Два инструктора в „Латино Ритъм“: единият води активен курс в понеделник 20:00–21:00,
    // другият – неактивен курс по същото време.
    private async Task<(int InactiveCourseId, int BusyInstructorId)> CreateInstructorConflictAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var school = await db.DanceSchools.SingleAsync(s => s.Name == "Латино Ритъм");
        var busy = new Instructor { FirstName = "Заета", LastName = "Инструкторка", DanceSchoolId = school.Id };
        var free = new Instructor { FirstName = "Свободен", LastName = "Инструктор", DanceSchoolId = school.Id };
        db.Instructors.AddRange(busy, free);
        await db.SaveChangesAsync();

        var active = await TestData.AddCourseAsync(db, school, busy, TestData.Salsa, "Румба вечер",
            sessions: (DayOfWeek.Monday, "20:00", "21:00"));
        var inactive = await TestData.AddCourseAsync(db, school, free, TestData.Salsa, "Ча-ча-ча (пауза)",
            isActive: false, sessions: (DayOfWeek.Monday, "20:00", "21:00"));
        return (inactive.Id, busy.Id);
    }

    private async Task<string> UserIdAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
    }
}
