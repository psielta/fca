using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;

namespace FCA_MauiApp.Data;

/// <summary>
/// Interceptor that enables WAL (Write-Ahead Logging) mode on SQLite connections.
/// WAL mode allows concurrent reads and writes, preventing "database is locked" errors.
/// </summary>
public class SqliteWalInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        EnableWalMode(connection);
        base.ConnectionOpened(connection, eventData);
    }

    public override Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        EnableWalMode(connection);
        return base.ConnectionOpenedAsync(connection, eventData, cancellationToken);
    }

    private static void EnableWalMode(DbConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode=WAL;";
        command.ExecuteNonQuery();
    }
}
