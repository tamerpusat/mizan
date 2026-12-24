using System.Reflection;
using System.Text.RegularExpressions;
using Mizan.IntegrationTests.Infrastructure;
using Mizan.Persistence;
using Npgsql;
using NpgsqlTypes;

namespace Mizan.IntegrationTests.Database;

/// <summary>
/// The usual price of handwritten SQL is that a typo or a renamed column only shows at runtime. Here
/// PostgreSQL plans every statement against the migrated schema, so it shows in the build.
/// </summary>
public sealed partial class SqlFileTests(PostgresServer server)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_statement_is_valid_for_the_current_schema()
    {
        await using var connection = new NpgsqlConnection(await server.CreateMigratedDatabaseAsync());
        await connection.OpenAsync(Cancellation);
        var broken = new List<string>();

        foreach (var (name, sql) in Statements())
        {
#pragma warning disable CA2100 // The statements come from the application itself.
            await using var command = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
            foreach (var parameter in ParameterNames().Matches(sql).Select(match => match.Groups[1].Value).Distinct())
            {
                command.Parameters.Add(new NpgsqlParameter(parameter, NpgsqlDbType.Unknown));
            }

            try
            {
                await command.PrepareAsync(Cancellation);
            }
            catch (PostgresException exception)
            {
                broken.Add($"{name}: {exception.MessageText}");
            }
        }

        broken.ShouldBeEmpty();
    }

    [Fact]
    public void Every_sql_file_is_used()
    {
        var files = typeof(DatabaseMigrator).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(SqlFile.ResourcePrefix, StringComparison.Ordinal))
            .Select(name => name[SqlFile.ResourcePrefix.Length..^".sql".Length]);

        Statements().Select(statement => statement.Name).ShouldBe(files, ignoreOrder: true);
    }

    private static IEnumerable<(string Name, string Sql)> Statements() =>
        from folder in typeof(Sql).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Static)
        from field in folder.GetFields()
        select ($"{folder.Name}.{field.Name}", (string)field.GetValue(null)!);

    [GeneratedRegex(@"@(\w+)")]
    private static partial Regex ParameterNames();
}
