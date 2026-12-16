using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DancingWebApp.Tests.Support;

namespace DancingWebApp.Tests.Integration;

// REST интерфейсът (/api) връща JSON и кодове за грешка вместо HTML страници.
public class ApiTests(DanceHubFactory factory) : IClassFixture<DanceHubFactory>
{
    [Fact]
    public async Task Styles_ReturnsAllDanceStyles()
    {
        var styles = await factory.CreateBrowser().GetFromJsonAsync<JsonElement>("/api/styles");

        Assert.Equal(7, styles.GetArrayLength());
        Assert.Contains(styles.EnumerateArray(), s => s.GetProperty("name").GetString() == "Салса");
    }

    [Fact]
    public async Task Courses_SupportsFiltersAndReturnsEnumsAsText()
    {
        var response = await factory.CreateBrowser().GetAsync("/api/courses?Level=Beginner&PageSize=2");
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, page.GetProperty("pageSize").GetInt32());
        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
        Assert.All(items, c => Assert.Contains(c.GetProperty("level").GetString(), new[] { "Beginner", "AllLevels" }));
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        // Кирилицата се връща като четим текст, а не като екранирани Unicode кодове.
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains(items[0].GetProperty("title").GetString()!, json);
        Assert.DoesNotContain(@"\u04", json);
    }

    [Fact]
    public async Task CourseAndSchool_ReturnDetails()
    {
        var client = factory.CreateBrowser();

        var course = await client.GetFromJsonAsync<JsonElement>("/api/courses/1");
        var school = await client.GetFromJsonAsync<JsonElement>("/api/schools/1");

        Assert.Equal("Салса за начинаещи", course.GetProperty("title").GetString());
        Assert.True(course.GetProperty("sessions").GetArrayLength() > 0);
        Assert.Equal("Латино Ритъм", school.GetProperty("name").GetString());
        Assert.True(school.GetProperty("courses").GetArrayLength() > 0);
    }

    [Theory]
    [InlineData("/api/courses/9999")]
    [InlineData("/api/schools/9999")]
    public async Task MissingItem_ReturnsProblemDetails(string url)
    {
        var response = await factory.CreateBrowser().GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/me/enrollments")]
    [InlineData("/api/me/schedule")]
    public async Task PersonalData_RequiresLoginAndReturns401InsteadOfRedirect(string url)
    {
        var response = await factory.CreateBrowser().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MyEnrollments_ReturnsDataOfLoggedInStudent()
    {
        var client = factory.CreateBrowser();
        await client.LoginAsAsync(DemoAccount.Student);

        var enrollments = await client.GetFromJsonAsync<JsonElement>("/api/me/enrollments");
        var schedule = await client.GetFromJsonAsync<JsonElement>("/api/me/schedule");

        Assert.Contains(enrollments.EnumerateArray(), e =>
            e.GetProperty("courseTitle").GetString() == "Салса за начинаещи" &&
            e.GetProperty("status").GetString() == "Approved");
        Assert.True(schedule.GetArrayLength() > 0);
    }

    [Fact]
    public async Task OpenApiDocument_DescribesTheApi()
    {
        var document = await factory.CreateBrowser().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.Equal("DanceHub REST API", document.GetProperty("info").GetProperty("title").GetString());
        Assert.True(document.GetProperty("paths").TryGetProperty("/api/courses", out _));
    }
}
