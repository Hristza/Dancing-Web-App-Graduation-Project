using System.Net;
using System.Text.RegularExpressions;
using DancingWebApp.Data.Seeding;

namespace DancingWebApp.Tests.Support;

// Тестов профил от демонстрационните данни.
public sealed record DemoAccount(string Email, string Password)
{
    public static readonly DemoAccount Admin = new(DbInitializer.DemoAdminEmail, DbInitializer.DemoAdminPassword);
    // Мария управлява „Латино Ритъм“ и „Студио „Арабеск“ (школи 1 и 2).
    public static readonly DemoAccount Manager = new("maria.petrova@example.com", DbInitializer.DemoManagerPassword);
    public static readonly DemoAccount Student = new("ivan.stoyanov@example.com", DbInitializer.DemoStudentPassword);
}

// Помощни методи, които правят същото като браузъра: отварят форма, вземат
// антифалшификационния токен от нея и я изпращат.
public static partial class BrowserExtensions
{
    [GeneratedRegex("<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    public static async Task<string> GetAntiforgeryTokenAsync(this HttpClient client, string pageUrl)
    {
        var response = await client.GetAsync(pageUrl);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = TokenPattern().Match(html);
        Assert.True(match.Success, $"Страницата {pageUrl} няма антифалшификационен токен.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    // Изпраща форма от страницата pageUrl към action (по подразбиране – към същия адрес).
    public static async Task<HttpResponseMessage> SubmitFormAsync(
        this HttpClient client, string pageUrl, IDictionary<string, string> fields, string? action = null)
    {
        var token = await client.GetAntiforgeryTokenAsync(pageUrl);
        var form = new Dictionary<string, string>(fields) { ["__RequestVerificationToken"] = token };
        return await client.PostAsync(action ?? pageUrl, new FormUrlEncodedContent(form));
    }

    public static async Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password)
    {
        return await client.SubmitFormAsync("/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password
        });
    }

    public static async Task LoginAsAsync(this HttpClient client, DemoAccount account)
    {
        var response = await client.LoginAsync(account.Email, account.Password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    public static string? RedirectPath(this HttpResponseMessage response) =>
        response.Headers.Location is { } location
            ? (location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString)
            : null;
}
