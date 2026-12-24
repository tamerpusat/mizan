using Mizan.Messaging;

namespace Mizan.BuildingBlocks.Tests.Messaging;

public sealed class SqlFileTests(PostgresServer server)
{
    private static readonly SqlStatements Statements = new(typeof(Sql));

    [Fact]
    public async Task Every_statement_is_valid_for_the_current_schema() =>
        await Statements.ShouldFitAsync(await server.CreateExampleDatabaseAsync());

    [Fact]
    public void Every_sql_file_is_used() => Statements.ShouldAllBeUsed();
}
