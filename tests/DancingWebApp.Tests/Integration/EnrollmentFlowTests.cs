using System.Net;
using DancingWebApp.Data;
using DancingWebApp.Data.Enums;
using DancingWebApp.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DancingWebApp.Tests.Integration;

// Основният сценарий от край до край: курсист се записва, управителят одобрява заявката,
// а курсът се появява в графика на курсиста.
public class EnrollmentFlowTests(DanceHubFactory factory) : IClassFixture<DanceHubFactory>
{
    // „Салса – напреднали“ (школа „Латино Ритъм“ на Мария), в който демонстрационните курсисти не са записани.
    private const int CourseId = 2;

    [Fact]
    public async Task StudentEnrolls_ManagerApproves_CourseAppearsInSchedule()
    {
        var student = factory.CreateBrowser();
        var registered = await student.SubmitFormAsync("/Account/Register", new Dictionary<string, string>
        {
            ["FirstName"] = "Петя",
            ["LastName"] = "Танцова",
            ["Email"] = "petya.flow@example.com",
            ["Password"] = "Parola123",
            ["ConfirmPassword"] = "Parola123",
            ["AcceptPrivacy"] = "true"
        });
        Assert.Equal(HttpStatusCode.Redirect, registered.StatusCode);

        // 1. Курсистът подава заявка.
        var enroll = await student.SubmitFormAsync($"/Courses/Details/{CourseId}",
            new Dictionary<string, string> { ["message"] = "Танцувам от две години." },
            $"/Courses/Enroll/{CourseId}");
        Assert.Equal(HttpStatusCode.Redirect, enroll.StatusCode);
        Assert.Equal(EnrollmentStatus.Pending, await GetStatusAsync("petya.flow@example.com"));
        Assert.Contains("Заявката е изпратена", await student.GetStringAsync($"/Courses/Details/{CourseId}"));

        // 2. Управителят вижда заявката и я одобрява.
        var manager = factory.CreateBrowser();
        await manager.LoginAsAsync(DemoAccount.Manager);
        Assert.Contains("Петя Танцова", await manager.GetStringAsync("/Manage/Enrollments"));
        var studentId = await GetUserIdAsync("petya.flow@example.com");
        var approve = await manager.SubmitFormAsync("/Manage/Enrollments", new Dictionary<string, string>
        {
            ["courseId"] = CourseId.ToString(),
            ["studentId"] = studentId
        }, "/Manage/Enrollments/Approve");
        Assert.Equal(HttpStatusCode.Redirect, approve.StatusCode);
        Assert.Equal(EnrollmentStatus.Approved, await GetStatusAsync("petya.flow@example.com"));

        // 3. Курсът е в седмичния график на курсиста.
        var myCourses = await student.GetStringAsync("/MyCourses");
        Assert.Contains("Салса – напреднали", myCourses);
    }

    [Fact]
    public async Task StudentCanCancelAndEnrollAgain()
    {
        var student = factory.CreateBrowser();
        await student.LoginAsAsync(DemoAccount.Student);
        const int hipHopForKids = 8;

        await student.SubmitFormAsync($"/Courses/Details/{hipHopForKids}", new Dictionary<string, string>(), $"/Courses/Enroll/{hipHopForKids}");
        Assert.Equal(EnrollmentStatus.Pending, await GetStatusAsync(DemoAccount.Student.Email, hipHopForKids));

        await student.SubmitFormAsync($"/Courses/Details/{hipHopForKids}", new Dictionary<string, string>(), $"/Courses/Cancel/{hipHopForKids}");
        Assert.Equal(EnrollmentStatus.Cancelled, await GetStatusAsync(DemoAccount.Student.Email, hipHopForKids));

        await student.SubmitFormAsync($"/Courses/Details/{hipHopForKids}", new Dictionary<string, string>(), $"/Courses/Enroll/{hipHopForKids}");
        Assert.Equal(EnrollmentStatus.Pending, await GetStatusAsync(DemoAccount.Student.Email, hipHopForKids));
    }

    [Fact]
    public async Task ManagerCannotApproveRequestsOfAnotherSchool()
    {
        var manager = factory.CreateBrowser();
        await manager.LoginAsAsync(DemoAccount.Manager);
        // Иван има чакаща заявка за „Хип-хоп хореография“ (школа на Георги).
        const int hipHop = 7;
        var ivanId = await GetUserIdAsync(DemoAccount.Student.Email);

        var response = await manager.SubmitFormAsync("/Manage/Enrollments", new Dictionary<string, string>
        {
            ["courseId"] = hipHop.ToString(),
            ["studentId"] = ivanId
        }, "/Manage/Enrollments/Approve");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", response.RedirectPath());
        Assert.Equal(EnrollmentStatus.Pending, await GetStatusAsync(DemoAccount.Student.Email, hipHop));
    }

    [Fact]
    public async Task ManagerCannotEnrollAsStudent()
    {
        var manager = factory.CreateBrowser();
        await manager.LoginAsAsync(DemoAccount.Manager);

        var response = await manager.SubmitFormAsync("/Courses/Details/4", new Dictionary<string, string>(), "/Courses/Enroll/4");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", response.RedirectPath());
    }

    private async Task<string> GetUserIdAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
    }

    private async Task<EnrollmentStatus?> GetStatusAsync(string email, int courseId = CourseId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Enrollments
            .Where(e => e.Student.Email == email && e.CourseId == courseId)
            .Select(e => (EnrollmentStatus?)e.Status)
            .SingleOrDefaultAsync();
    }
}
