using System.Reflection;
using System.Text.RegularExpressions;
using Mizan.Database;
using Npgsql;
using NpgsqlTypes;

namespace Mizan.Testing;

/// <summary>
/// The usual price of handwritten SQL is that a typo or a renamed column only shows at runtime. Here
/// PostgreSQL plans every statement against the migrated schema, so it shows in the build.
/// </summary>
/// <param name="catalogue">The class "Sql" of a project, which names its statements.</param>
public sealed partial class SqlStatements(Type catalogue)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async Task ShouldFitAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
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

    public void ShouldAllBeUsed() =>
        Statements().Select(statement => statement.Name).ShouldBe(new SqlFolder(catalogue.Assembly).Names, ignoreOrder: true);

    private IEnumerable<(string Name, string Sql)> Statements() =>
        from folder in catalogue.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Static)
        from field in folder.GetFields()
        select ($"{folder.Name}.{field.Name}", (string)field.GetValue(null)!);

    [GeneratedRegex(@"@(\w+)")]
    private static partial Regex ParameterNames();
}
