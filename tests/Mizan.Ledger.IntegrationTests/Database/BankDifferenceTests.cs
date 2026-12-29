using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Mizan.Ledger.Persistence;
using Mizan.UseCases.Diagnostics;
using Npgsql;

namespace Mizan.Ledger.IntegrationTests.Database;

/// <summary>What counts as a difference, and how the differences are counted.</summary>
public sealed class BankDifferenceTests(PostgresServer server) : IAsyncLifetime
{
    private string _database = string.Empty;
    private NpgsqlConnection _connection = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = await server.CreateLedgerDatabaseAsync();
        _connection = new NpgsqlConnection(_database);
        await _connection.OpenAsync(Cancellation);
        await RunAsync(
            """
            INSERT INTO users VALUES
                ('00000000-0000-0000-0000-000000000001', 'a@mizan.test', 'A', 'hash', 'Customer', now());
            INSERT INTO accounts (id, kind, currency, opened_at, owner_id, number, balance, daily_transfer_limit, status)
            VALUES ('00000000-0000-0000-0000-00000000000a', 'Wallet', 'TRY', now(), '00000000-0000-0000-0000-000000000001', 'A', 0, 100, 'Active');

            UPDATE bank_accounts SET known_until = '2026-01-15T12:00:00Z';
            """);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    /// <summary>
    /// Before that, money came with a click, and no bank knew about it. What was reversed later belongs to the same story.
    /// </summary>
    [Fact]
    public async Task What_is_older_than_the_comparison_does_not_count()
    {
        await RunAsync(Booking(1, "Deposit", 10, "08:59") + Booking(2, "Deposit", 20, "08:59"));
        await RunAsync("UPDATE bank_accounts SET first_open_entry = (SELECT max(id) + 1 FROM ledger_entries)");

        await RunAsync(Booking(3, "Reversal", -20, "10:00", followUpOf: 2));

        (await GetDifferencesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task What_the_bank_cannot_know_yet_does_not_count()
    {
        await RunAsync(Booking(1, "Deposit", 10, "12:00") + Booking(2, "Deposit", 20, "11:59"));

        (await GetDifferencesAsync()).ShouldBe([(2, 0, 20)]);
    }

    /// <summary>Whoever pays a second before midnight is on the statement of that day, and in the ledger on the next.</summary>
    [Fact]
    public async Task It_makes_no_difference_when_both_have_booked_it()
    {
        await RunAsync(Line("a", 1, 10, "11:59") + Booking(1, "Deposit", 10, "12:01"));

        (await GetDifferencesAsync()).ShouldBeEmpty();
    }

    /// <summary>Otherwise it would take longer every day to find out that everything is fine.</summary>
    [Fact]
    public async Task What_both_agree_on_is_closed_and_not_looked_at_again()
    {
        await RunAsync(Line("a", 1, 10, "10:00") + Booking(1, "Deposit", 10, "10:00"));
        (await CountOpenAsync()).ShouldBe((1, 1, 0));

        await CloseAsync();

        (await CountOpenAsync()).ShouldBe((0, 0, 0));
    }

    [Fact]
    public async Task The_last_hour_stays_open()
    {
        await RunAsync(
            Line("a", 1, 10, "10:59") + Booking(1, "Deposit", 10, "10:59")
            + Line("b", 2, 20, "11:00") + Booking(2, "Deposit", 20, "11:00"));

        await CloseAsync();

        (await CountOpenAsync()).ShouldBe((1, 1, 0));
    }

    /// <summary>With them, not everything has to stay open that has happened since then.</summary>
    [Fact]
    public async Task What_is_different_is_carried_forward_until_it_is_settled()
    {
        await RunAsync(
            Line("a", 1, 10, "10:00") + Booking(2, "Deposit", 20, "10:00") + Line("c", 3, 30, "10:01") + Explanation(3, 30, 0)
            + Line("d", 4, 40, "10:02") + Booking(4, "Deposit", 40, "10:02"));

        await CloseAsync();
        await CloseAsync();

        (await CountOpenAsync()).ShouldBe((0, 0, 3));
        (await GetDifferencesAsync()).ShouldBe([(1, 10, 0), (2, 0, 20), (3, 30, 0)]);

        await RunAsync(Booking(1, "Deposit", 10, "10:59"));
        (await GetDifferencesAsync()).ShouldBe([(2, 0, 20), (3, 30, 0)]);
        await CloseAsync();
        (await CountOpenAsync()).ShouldBe((0, 0, 2));
    }

    /// <summary>Whoever pays with a stolen card has the money for weeks before the bank takes it back.</summary>
    [Fact]
    public async Task What_happens_later_counts_together_with_what_is_closed()
    {
        await RunAsync(Line("a", 1, 10, "10:00") + Booking(1, "Deposit", 10, "10:00"));
        await CloseAsync();

        await RunAsync(Line("b", 1, -10, "11:59"));

        (await GetDifferencesAsync()).ShouldBe([(1, 0, 10)]);
    }

    /// <summary>Whoever writes something into the database can also choose the time that stands next to it.</summary>
    [Fact]
    public async Task What_is_forged_cannot_hide_in_the_past()
    {
        await RunAsync(
            Line("a", 1, 10, "10:00") + Booking(1, "Deposit", 10, "10:00") + Line("b", 2, 20, "11:30") + Booking(2, "Deposit", 20, "11:30"));
        await CloseAsync();

        await RunAsync(Booking(3, "Deposit", 5000, "00:01"));
        await CloseAsync();

        (await GetDifferencesAsync()).ShouldBe([(3, 0, 5000)]);
        (await CountOpenAsync()).ShouldBe((1, 2, 1));
    }

    /// <summary>What the alerts are about.</summary>
    [Fact]
    public async Task What_nobody_has_explained_is_counted()
    {
        await RunAsync(
            Line("a", 1, 10, "10:00") + Line("b", 2, 20, "10:00") + Line("c", 3, 30, "10:00") + Explanation(2, 20, 0));
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddMetrics()
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, 13, 0, 0, TimeSpan.Zero)))
            .AddPersistence(_database)
            .BuildServiceProvider();
        using var differences = Measure<long>("mizan.bank.differences");
        using var silence = Measure<double>("mizan.bank.silence");

        var monitor = services.GetServices<IHostedService>().OfType<BankMonitor>().Single();
        await monitor.StartAsync(Cancellation);

        (await Eventually.GetAsync(() => ReadAsync(differences), values => values.Count > 0))[^1].Value.ShouldBe(2);
        (await ReadAsync(silence))[^1].Value.ShouldBe(TimeSpan.FromHours(1).TotalSeconds);
        await monitor.StopAsync(Cancellation);

        MetricCollector<T> Measure<T>(string name)
            where T : struct => new(services.GetRequiredService<IMeterFactory>(), Telemetry.Name, name);

        static Task<IReadOnlyList<CollectedMeasurement<T>>> ReadAsync<T>(MetricCollector<T> collector)
            where T : struct
        {
            collector.RecordObservableInstruments();
            return Task.FromResult(collector.GetMeasurementSnapshot());
        }
    }

    private static string Booking(int id, string type, decimal amount, string time, int? followUpOf = null) =>
        $"""
        INSERT INTO ledger_transactions (id, type, amount, currency, initiated_by, follow_up_of, posted_at)
        VALUES ('{Id(id)}', '{type}', abs({amount}), 'TRY', '00000000-0000-0000-0000-000000000001',
                {(followUpOf is { } original ? $"'{Id(original)}'" : "NULL")}, '2026-01-15T{time}:00Z');
        INSERT INTO ledger_entries (transaction_id, account_id, currency, amount, posted_at)
        SELECT '{Id(id)}', id, 'TRY', CASE kind WHEN 'Wallet' THEN {amount} ELSE -({amount}) END, '2026-01-15T{time}:00Z'
        FROM accounts WHERE kind IN ('Wallet', 'Settlement') AND currency = 'TRY';
        """;

    private static string Line(string id, int reference, decimal amount, string time) =>
        $"""
        INSERT INTO bank_lines (currency, id, reference, amount, booked_at)
        VALUES ('TRY', '{id}', '{Id(reference)}', {amount}, '2026-01-15T{time}:00Z');
        """;

    private static string Explanation(int reference, decimal atBank, decimal inLedger) =>
        $"""
        INSERT INTO bank_explanations (currency, reference, at_bank, in_ledger, note, explained_by, explained_at)
        VALUES ('TRY', '{Id(reference)}', {atBank}, {inLedger}, 'A fee', '00000000-0000-0000-0000-000000000001', now());
        """;

    private static string Id(int number) => $"00000000-0000-0000-0000-1{number:00000000000}";

    private async Task<IReadOnlyList<(int Reference, decimal AtBank, decimal InLedger)>> GetDifferencesAsync()
    {
        await using var command = new NpgsqlCommand(
            "SELECT right(reference::text, 2)::integer, at_bank, in_ledger FROM bank_differences ORDER BY 1", _connection);
        await using var reader = await command.ExecuteReaderAsync(Cancellation);
        var differences = new List<(int, decimal, decimal)>();
        while (await reader.ReadAsync(Cancellation))
        {
            differences.Add((reader.GetInt32(0), reader.GetDecimal(1), reader.GetDecimal(2)));
        }

        return differences;
    }

    /// <returns>How much has to be looked at: lines of the bank, entries of the ledger, and what was carried forward.</returns>
    private async Task<(long Lines, long Entries, long Carried)> CountOpenAsync()
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT (SELECT count(*) FROM bank_lines WHERE is_open),
                   (SELECT count(*) FROM bank_bookings JOIN bank_accounts USING (currency) WHERE entry_id >= first_open_entry),
                   (SELECT count(*) FROM bank_open_items)
            """,
            _connection);
        await using var reader = await command.ExecuteReaderAsync(Cancellation);
        await reader.ReadAsync(Cancellation);
        return (reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2));
    }

    /// <summary>What the ledger does after every statement.</summary>
    private async Task CloseAsync()
    {
#pragma warning disable CA2100 // A statement of the application itself
        await using var command = new NpgsqlCommand(Sql.Bank.CloseBooks, _connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("Currency", "TRY");
        await command.ExecuteNonQueryAsync(Cancellation);
    }

    private async Task RunAsync(string statements)
    {
#pragma warning disable CA2100 // Test data
        await using var command = new NpgsqlCommand(statements, _connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync(Cancellation);
    }
}
