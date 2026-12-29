using System.Text.Json;
using Npgsql;

namespace Mizan.TestBank;

public interface IJournal
{
    /// <summary>Everything that has ever happened, in the order in which it did.</summary>
    Task<IReadOnlyList<Fact>> ReadAsync();

    /// <summary>All of it, or nothing.</summary>
    Task AppendAsync(IReadOnlyCollection<Fact> facts);
}

/// <summary>For tests that are over before anybody could forget something.</summary>
public sealed class NoJournal : IJournal
{
    public Task<IReadOnlyList<Fact>> ReadAsync() => Task.FromResult<IReadOnlyList<Fact>>([]);

    public Task AppendAsync(IReadOnlyCollection<Fact> facts) => Task.CompletedTask;
}

public sealed class PostgresJournal(NpgsqlDataSource database) : IJournal
{
    public async Task<IReadOnlyList<Fact>> ReadAsync()
    {
        await using var create = database.CreateCommand(
            "CREATE TABLE IF NOT EXISTS journal (id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, fact json NOT NULL)");
        await create.ExecuteNonQueryAsync();

        await using var select = database.CreateCommand("SELECT fact FROM journal ORDER BY id");
        await using var reader = await select.ExecuteReaderAsync();
        var facts = new List<Fact>();
        while (await reader.ReadAsync())
        {
            facts.Add(JsonSerializer.Deserialize<Fact>(reader.GetString(0), JsonSerializerOptions.Web)!);
        }

        return facts;
    }

    public async Task AppendAsync(IReadOnlyCollection<Fact> facts)
    {
        await using var insert = database.CreateCommand(
            "INSERT INTO journal (fact) SELECT fact FROM unnest($1::json[]) WITH ORDINALITY AS facts (fact, position) ORDER BY position");
        insert.Parameters.AddWithValue(
            facts.Select(fact => JsonSerializer.Serialize(fact, JsonSerializerOptions.Web)).ToArray());
        await insert.ExecuteNonQueryAsync();
    }
}
