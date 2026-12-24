using Mizan.Notifications.Persistence;

namespace Mizan.Notifications.Tests;

public sealed class SqlFileTests(PostgresServer server)
{
    private static readonly SqlStatements Statements = new(typeof(Sql));

    [Fact]
    public async Task Every_statement_is_valid_for_the_current_schema() =>
        await Statements.ShouldFitAsync(await server.CreateMigratedDatabaseAsync(typeof(Sql).Assembly));

    [Fact]
    public void Every_sql_file_is_used() => Statements.ShouldAllBeUsed();
}
