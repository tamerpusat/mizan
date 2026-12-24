using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Mizan.Database;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Mizan.Testing;

/// <summary>
/// One real PostgreSQL server for the whole run, in a container. Set MIZAN_TEST_POSTGRES to a connection
/// string to use an existing server instead.
/// </summary>
public sealed class PostgresServer : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private string _adminConnectionString = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var existingServer = Environment.GetEnvironmentVariable("MIZAN_TEST_POSTGRES");
        if (!string.IsNullOrEmpty(existingServer))
        {
            _adminConnectionString = existingServer;
            return;
        }

        _container = new PostgreSqlBuilder("postgres:17")
            .WithEnvironment("POSTGRES_INITDB_ARGS", "--locale-provider=builtin --locale=C.UTF-8")
            .WithCommand("-c", "max_connections=300")
            .Build();
        await _container.StartAsync();
        _adminConnectionString = _container.GetConnectionString();
    }

    public async Task<string> CreateEmptyDatabaseAsync()
    {
        var name = $"mizan_{Guid.NewGuid():N}";

        await using var connection = new NpgsqlConnection(_adminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The name is generated two lines up, and identifiers cannot be parameters.
        command.CommandText = $"CREATE DATABASE {name}";
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();

        return new NpgsqlConnectionStringBuilder(_adminConnectionString) { Database = name }.ConnectionString;
    }

    /// <param name="scripts">The assemblies that contain the migrations.</param>
    public async Task<string> CreateMigratedDatabaseAsync(params Assembly[] scripts)
    {
        var connectionString = await CreateEmptyDatabaseAsync();
        await Migrator(connectionString, scripts).MigrateAsync(CancellationToken.None);
        return connectionString;
    }

    public static DatabaseMigrator Migrator(string connectionString, params Assembly[] scripts) => new(
        connectionString,
        scripts.Select(assembly => new MigrationScripts(assembly)),
        NullLogger<DatabaseMigrator>.Instance);

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
