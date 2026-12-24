using Microsoft.Extensions.Logging.Abstractions;
using Mizan.IntegrationTests.Infrastructure;
using Mizan.Persistence;
using Npgsql;

namespace Mizan.IntegrationTests.Database;

public sealed class MigrationTests(PostgresServer server)
{
    [Fact]
    public async Task Several_instances_can_start_on_an_empty_database_at_once()
    {
        var connectionString = await server.CreateEmptyDatabaseAsync();

        await Parallel.ForEachAsync(
            Enumerable.Range(0, 5),
            new ParallelOptions { MaxDegreeOfParallelism = 5, CancellationToken = TestContext.Current.CancellationToken },
            async (_, cancellation) =>
                await new DatabaseMigrator(connectionString, NullLogger<DatabaseMigrator>.Instance).MigrateAsync(cancellation));

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT count(*) = count(DISTINCT scriptname) AND count(*) > 0 FROM schemaversions", connection);
        (await command.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ShouldBe(true);
    }
}
