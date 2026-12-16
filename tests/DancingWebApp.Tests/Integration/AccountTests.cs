using System.Net;
using DancingWebApp.Tests.Support;

namespace DancingWebApp.Tests.Integration;

public class AccountTests(DanceHubFactory factory) : IClassFixture<DanceHubFactory>
{
    [Fact]
    public async Task Register_CreatesStudentAndSignsIn()
    {
        var client = factory.CreateBrowser();

        var response = await client.SubmitFormAsync("/Account/Register", RegistrationForm("new.student@example.com"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Courses", response.RedirectPath());
        var myCourses = await client.GetAsync("/MyCourses");
        Assert.Equal(HttpStatusCode.OK, myCourses.StatusCode);
        Assert.Contains("Тест", await myCourses.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Register_RequiresPrivacyConsent()
    {
        var form = RegistrationForm("no.consent@example.com");
        form.Remove("AcceptPrivacy");

        var response = await factory.CreateBrowser().SubmitFormAsync("/Account/Register", form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Трябва да приемете политиката за поверителност.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Register_RejectsTakenEmailAndWeakPassword()
    {
        var taken = await factory.CreateBrowser().SubmitFormAsync("/Account/Register", RegistrationForm(DemoAccount.Student.Email));
        var weakForm = RegistrationForm("weak.password@example.com");
        weakForm["Password"] = weakForm["ConfirmPassword"] = "parolaparola";
        var weak = await factory.CreateBrowser().SubmitFormAsync("/Account/Register", weakForm);

        Assert.Equal(HttpStatusCode.OK, taken.StatusCode);
        Assert.Contains("Вече има регистриран потребител", await taken.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, weak.StatusCode);
        Assert.Contains("цифра", await weak.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_WithWrongPasswordShowsError()
    {
        var response = await factory.CreateBrowser().LoginAsync(DemoAccount.Student.Email, "Wrong-password1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Грешен имейл или парола.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        var client = factory.CreateBrowser();
        await client.LoginAsAsync(DemoAccount.Student);

        var logout = await client.SubmitFormAsync("/Account/Profile", new Dictionary<string, string>(), "/Account/Logout");
        var afterLogout = await client.GetAsync("/MyCourses");

        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
        Assert.StartsWith("/Account/Login", afterLogout.RedirectPath());
    }

    private static Dictionary<string, string> RegistrationForm(string email) => new()
    {
        ["FirstName"] = "Тест",
        ["LastName"] = "Тестов",
        ["Email"] = email,
        ["Password"] = "Parola123",
        ["ConfirmPassword"] = "Parola123",
        ["AcceptPrivacy"] = "true"
    };
}

public class RateLimitTests(StrictRateLimitFactory factory) : IClassFixture<StrictRateLimitFactory>
{
    [Fact]
    public async Task Login_IsLimitedToFewAttemptsPerMinute()
    {
        var client = factory.CreateBrowser();
        var statuses = new List<HttpStatusCode>();

        for (var attempt = 0; attempt < 4; attempt++)
        {
            statuses.Add((await client.LoginAsync(DemoAccount.Student.Email, "Wrong-password1")).StatusCode);
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }
}
