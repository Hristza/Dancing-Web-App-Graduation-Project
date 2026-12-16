using DancingWebApp.Data;
using DancingWebApp.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DancingWebApp.Tests.Support;

// Временна SQLite база данни в паметта за тестовете на услугите.
// Всеки тест получава нова празна база (с ролите и танцовите стилове от модела),
// затова тестовете не си влияят един на друг.
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly List<ApplicationDbContext> contexts = [];

    public TestDatabase()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        SqliteUnicodeInterceptor.RegisterFunctions(connection);

        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    // Нов контекст към същата база – за да се провери какво реално е записано.
    // По желание с прехващачи, напр. за симулиране на грешка от базата при запис.
    public ApplicationDbContext CreateContext(params IInterceptor[] interceptors)
    {
        var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).AddInterceptors(interceptors).Options);
        contexts.Add(context);
        return context;
    }

    public void Dispose()
    {
        foreach (var context in contexts)
        {
            context.Dispose();
        }
        connection.Dispose();
    }
}
