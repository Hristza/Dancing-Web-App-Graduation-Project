using System.Net;
using DancingWebApp.Tests.Support;

namespace DancingWebApp.Tests.Integration;

// Публичните страници се отварят без вход и показват данните от базата.
public class PublicPagesTests(DanceHubFactory factory) : IClassFixture<DanceHubFactory>
{
    [Theory]
    [InlineData("/", "Намерете своя танц")]
    [InlineData("/Courses", "Курсове")]
    [InlineData("/Courses/Details/1", "Салса за начинаещи")]
    [InlineData("/Schools", "Школи")]
    [InlineData("/Schools/Details/1", "Латино Ритъм")]
    [InlineData("/Styles", "Танцови стилове")]
    [InlineData("/Home/Privacy", "Поверителност")]
    [InlineData("/Account/Login", "Вход")]
    [InlineData("/Account/Register", "Регистрация")]
    public async Task Page_OpensWithoutLogin(string url, string expectedTitle)
    {
        var response = await factory.CreateBrowser().GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains($"<title>{expectedTitle}", html);
        Assert.Contains("DanceHub", html);
    }

    [Fact]
    public async Task Courses_SearchIgnoresCaseOfCyrillicLetters()
    {
        var html = await factory.CreateBrowser().GetStringAsync("/Courses?Search=салса");

        Assert.Contains("Салса за начинаещи", html);
        Assert.DoesNotContain("Хип-хоп хореография", html);
    }

    [Fact]
    public async Task Courses_FilterByCityShowsOnlyThatCity()
    {
        var html = await factory.CreateBrowser().GetStringAsync("/Courses?City=Пловдив");

        Assert.Contains("Хип-хоп хореография", html);
        Assert.DoesNotContain("Салса за начинаещи", html);
    }

    [Theory]
    [InlineData("/no-such-page")]
    [InlineData("/Courses/Details/9999")]
    [InlineData("/Schools/Details/9999")]
    public async Task MissingPage_ShowsFriendlyNotFoundPage(string url)
    {
        var response = await factory.CreateBrowser().GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Страницата не е намерена", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Responses_ContainSecurityHeaders()
    {
        var response = await factory.CreateBrowser().GetAsync("/");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("script-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
    }

    [Fact]
    public async Task StaticFiles_AreServed()
    {
        var response = await factory.CreateBrowser().GetAsync("/css/site.css");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
