using System.Data.Common;
using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DancingWebApp.Infrastructure;

// Вградените функции lower() и upper() на SQLite работят само с латиница.
// При отваряне на връзката те се заменят с версии, които познават и кирилицата,
// за да работи търсенето без значение от малки и главни букви („салса“ = „Салса“).
// При SQL Server това не е нужно – там сравнението по подразбиране не различава регистъра.
public sealed class SqliteUnicodeInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) =>
        RegisterFunctions(connection);

    public override Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        RegisterFunctions(connection);
        return Task.CompletedTask;
    }

    // Публичен, за да може и вече отворена връзка (напр. база в паметта при тестовете) да получи функциите.
    public static void RegisterFunctions(DbConnection connection)
    {
        if (connection is SqliteConnection sqlite)
        {
            sqlite.CreateFunction("lower", (string? value) => value?.ToLower(CultureInfo.InvariantCulture), isDeterministic: true);
            sqlite.CreateFunction("upper", (string? value) => value?.ToUpper(CultureInfo.InvariantCulture), isDeterministic: true);
        }
    }
}
