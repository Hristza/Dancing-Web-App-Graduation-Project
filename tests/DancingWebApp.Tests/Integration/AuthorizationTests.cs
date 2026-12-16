using System.Net;
using DancingWebApp.Tests.Support;

namespace DancingWebApp.Tests.Integration;

// Всяка роля вижда само своите страници.
public class AuthorizationTests(DanceHubFactory factory) : IClassFixture<DanceHubFactory>
{
    [Theory]
    [InlineData("/MyCourses")]
    [InlineData("/Account/Profile")]
    [InlineData("/Manage")]
    [InlineData("/Manage/Courses")]
    [InlineData("/Admin")]
    [InlineData("/Admin/Users")]
    public async Task Anonymous_IsSentToLoginPage(string url)
    {
        var response = await factory.CreateBrowser().GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login?ReturnUrl=", response.RedirectPath());
    }

    [Theory]
    [InlineData("/Manage")]
    [InlineData("/Manage/Enrollments")]
    [InlineData("/Admin")]
    public async Task Student_CannotOpenManagementPages(string url)
    {
        var client = factory.CreateBrowser();
        await client.LoginAsAsync(DemoAccount.Student);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", response.RedirectPath());
    }

    [Fact]
    public async Task Student_OpensOwnCourses()
    {
        var client = factory.CreateBrowser();
        await client.LoginAsAsync(DemoAccount.Student);

        var html = await client.GetStringAsync("/MyCourses");

        Assert.Contains("Салса за начинаещи", html);
    }

    [Theory]
    [InlineData("/Manage", HttpStatusCode.OK)]
    [InlineData("/Manage/Courses/Edit/1", HttpStatusCode.OK)]       // курс от нейна школа
    [InlineData("/Manage/Courses/Edit/7", HttpStatusCode.Redirect)] // курс от чужда школа
    [InlineData("/Manage/Schools/Edit/3", HttpStatusCode.Redirect)] // чужда школа
    [InlineData("/Admin", HttpStatusCode.Redirect)]
    public async Task Manager_ManagesOnlyOwnSchools(string url, HttpStatusCode expected)
    {
        var client = factory.CreateBrowser();
        await client.LoginAsAsync(DemoAccount.Manager);

        var response = await client.GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Redirect)
        {
            Assert.StartsWith("/Account/AccessDenied", response.RedirectPath());
        }
    }

    [Theory]
    [InlineData("/Admin")]
    [InlineData("/Admin/Users")]
    [InlineData("/Admin/Styles")]
    [InlineData("/Manage/Schools/Edit/3")]
    public async Task Administrator_OpensEverything(string url)
    {
        var client = factory.CreateBrowser();
        await client.LoginAsAsync(DemoAccount.Admin);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task FormWithoutAntiforgeryToken_IsRejected()
    {
        var client = factory.CreateBrowser();
        await client.LoginAsAsync(DemoAccount.Student);

        // Опит за CSRF: заявка без скрития токен от формата.
        var response = await client.PostAsync("/Courses/Enroll/2", new FormUrlEncodedContent([]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_RejectsExternalReturnUrl()
    {
        var client = factory.CreateBrowser();

        var response = await client.SubmitFormAsync("/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = DemoAccount.Student.Email,
            ["Password"] = DemoAccount.Student.Password,
            ["ReturnUrl"] = "https://evil.example.com/"
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.RedirectPath());
    }
}
