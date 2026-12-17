using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace DancingWebApp.Tests.Support;

// Стартира цялото приложение в паметта (без истински уеб сървър) с отделна
// временна SQLite база и демонстрационните данни – школи, курсове и тестови профили.
public class DanceHubFactory : WebApplicationFactory<Program>
{
    private readonly string databasePath =
        Path.Combine(Path.GetTempPath(), $"dancehub-tests-{Guid.NewGuid():N}.db");

    // Колко опита за вход/регистрация в минута са позволени (в тестовете – практически без ограничение).
    protected virtual int AuthRequestsPerMinute => 1000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:Sqlite", $"Data Source={databasePath}");
        builder.UseSetting("Seed:DemoData", "true");
        builder.UseSetting("Security:AuthRequestsPerMinute", AuthRequestsPerMinute.ToString());
    }

    // Клиент, който пази бисквитките (вход) и не следва пренасочванията автоматично,
    // за да може тестът да провери къде точно пренасочва приложението.
    public HttpClient CreateBrowser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { databasePath, databasePath + "-wal", databasePath + "-shm" })
        {
            File.Delete(file);
        }
        GC.SuppressFinalize(this);
    }
}

// Същото приложение, но със строг лимит за опитите за вход – за теста на защитата от отгатване на пароли.
public sealed class StrictRateLimitFactory : DanceHubFactory
{
    protected override int AuthRequestsPerMinute => 3;
}
