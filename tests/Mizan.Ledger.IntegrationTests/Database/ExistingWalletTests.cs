using System.Text.Json;
using Mizan.Database;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Npgsql;

namespace Mizan.Ledger.IntegrationTests.Database;

/// <summary>
/// A service that is new wants to know about wallets that are not new. So one of the migrations has to say what would have
/// been said, if somebody had listened.
/// </summary>
public sealed class ExistingWalletTests(PostgresServer server)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Wallets_from_before_are_made_known()
    {
        await using var connection = new NpgsqlConnection(await server.CreateLedgerDatabaseAsync());
        await connection.OpenAsync(Cancellation);
        await RunAsync(
            connection,
            """
            INSERT INTO users VALUES
                ('00000000-0000-0000-0000-000000000001', 'a@mizan.test', 'Ayşe Yılmaz', 'hash', 'Customer', now());
            INSERT INTO accounts (id, kind, currency, opened_at, owner_id, number, balance, daily_transfer_limit, status)
            VALUES
                ('00000000-0000-0000-0000-00000000000a', 'Wallet', 'TRY', '2026-01-15T09:30:00Z', '00000000-0000-0000-0000-000000000001', 'A', 0, 100, 'Active'),
                ('00000000-0000-0000-0000-00000000000b', 'Wallet', 'EUR', '2026-01-15T09:31:00Z', '00000000-0000-0000-0000-000000000001', 'B', 0, 100, 'Frozen');
            """);

        await RunAsync(connection, ReadMigration("0010_tell_about_existing_wallets"));

        await using var command = new NpgsqlCommand(
            "SELECT name, payload, occurred_at < now() - interval '1 minute' FROM messaging.outbox ORDER BY occurred_at", connection);
        await using var reader = await command.ExecuteReaderAsync(Cancellation);
        var messages = new List<(string Name, string Currency, bool IsOld)>();
        while (await reader.ReadAsync(Cancellation))
        {
            var content = JsonSerializer.Deserialize<JsonElement>(reader.GetString(1));
            content.GetProperty("wallet").GetProperty("ownerId").GetGuid()
                .ShouldBe(new("00000000-0000-0000-0000-000000000001"));
            messages.Add((reader.GetString(0), content.GetProperty("currency").GetString()!, reader.GetBoolean(2)));
        }

        messages.ShouldBe(
        [
            ("ledger.events.wallet-opened.v1", "TRY", true),
            ("ledger.events.wallet-opened.v1", "EUR", true),
            ("ledger.events.wallet-frozen.v1", "EUR", false),
        ]);
    }

    private static string ReadMigration(string name)
    {
        var assembly = typeof(Persistence.DependencyInjection).Assembly;
        using var stream = assembly.GetManifestResourceStream(
            assembly.GetManifestResourceNames().Single(resource => resource.EndsWith($"{name}.sql", StringComparison.Ordinal)))!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static async Task RunAsync(NpgsqlConnection connection, string statements)
    {
#pragma warning disable CA2100 // Test data, and a migration of the application itself.
        await using var command = new NpgsqlCommand(statements, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync(Cancellation);
    }
}
