using Microsoft.Extensions.Logging.Abstractions;
using Mizan.IntegrationTests.Infrastructure;
using Mizan.Persistence;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace Mizan.IntegrationTests.Infrastructure;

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

        _container = new PostgreSqlBuilder("postgres:17-alpine")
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

    public async Task<string> CreateMigratedDatabaseAsync()
    {
        var connectionString = await CreateEmptyDatabaseAsync();
        await new DatabaseMigrator(connectionString, NullLogger<DatabaseMigrator>.Instance)
            .MigrateAsync(CancellationToken.None);
        return connectionString;
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
