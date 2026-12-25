using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Npgsql;

namespace Mizan.Ledger.IntegrationTests.Database;

/// <summary>
/// Bypasses the application and writes to the tables directly, the way a bug or a careless script would.
/// The database has to refuse on its own.
/// </summary>
public sealed class LedgerRulesTests(PostgresServer server) : IAsyncLifetime
{
    private NpgsqlConnection _connection = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _connection = new NpgsqlConnection(await server.CreateLedgerDatabaseAsync());
        await _connection.OpenAsync(Cancellation);
        await RunAsync(
            """
            INSERT INTO users VALUES
                ('00000000-0000-0000-0000-000000000001', 'a@mizan.test', 'A', 'hash', 'Customer', now()),
                ('00000000-0000-0000-0000-000000000002', 'b@mizan.test', 'B', 'hash', 'Customer', now());

            INSERT INTO accounts (id, kind, currency, opened_at, owner_id, number, balance, daily_transfer_limit, status)
            VALUES
                ('00000000-0000-0000-0000-00000000000a', 'Wallet', 'TRY', now(), '00000000-0000-0000-0000-000000000001', 'A', 90, 100, 'Active'),
                ('00000000-0000-0000-0000-00000000000b', 'Wallet', 'TRY', now(), '00000000-0000-0000-0000-000000000002', 'B', 10, 100, 'Active'),
                ('00000000-0000-0000-0000-00000000000c', 'Wallet', 'USD', now(), '00000000-0000-0000-0000-000000000002', 'C', 10, 100, 'Active');

            -- Easier to tell apart if their ids are known.
            UPDATE accounts SET id = '00000000-0000-0000-0000-00000000000d' WHERE kind = 'InTransit' AND currency = 'TRY';
            UPDATE accounts SET id = '00000000-0000-0000-0000-00000000000e' WHERE kind = 'Settlement' AND currency = 'TRY';
            """);
        await RunAsync(Transaction(id: 1) + Entry(1, 'a', -10) + Entry(1, 'b', 10));
    }

    [Fact]
    public Task Entries_that_do_not_add_up_to_zero_cannot_be_committed() =>
        ShouldBeRefusedAsync(
            Transaction(id: 2) + Entry(2, 'a', -10) + Entry(2, 'b', 9.99m), PostgresErrorCodes.CheckViolation);

    [Fact]
    public Task A_transaction_without_entries_cannot_be_committed() =>
        ShouldBeRefusedAsync(Transaction(id: 2), PostgresErrorCodes.CheckViolation);

    [Fact]
    public Task Entries_cannot_be_added_to_a_finished_transaction() =>
        ShouldBeRefusedAsync(Entry(1, 'b', 5), PostgresErrorCodes.CheckViolation);

    [Fact]
    public Task Currencies_cannot_be_mixed() =>
        ShouldBeRefusedAsync(
            Transaction(id: 2) + Entry(2, 'a', -10) + Entry(2, 'c', 10), PostgresErrorCodes.ForeignKeyViolation);

    [Theory]
    [InlineData("UPDATE ledger_entries SET amount = 1")]
    [InlineData("UPDATE ledger_transactions SET description = 'rewritten'")]
    [InlineData("DELETE FROM ledger_entries")]
    [InlineData("DELETE FROM ledger_transactions")]
    [InlineData("TRUNCATE ledger_entries")]
    [InlineData("TRUNCATE ledger_transactions CASCADE")]
    public Task History_cannot_be_rewritten(string statement) =>
        ShouldBeRefusedAsync(statement, PostgresErrorCodes.RestrictViolation);

    [Fact]
    public Task A_balance_cannot_go_below_zero() =>
        ShouldBeRefusedAsync(
            "UPDATE accounts SET balance = balance - 1000 WHERE number = 'A'", PostgresErrorCodes.CheckViolation);

    [Fact]
    public async Task A_transaction_can_only_be_reversed_once()
    {
        await RunAsync(Transaction(id: 2, "Reversal", followUpOf: 1) + Entry(2, 'a', 10) + Entry(2, 'b', -10));

        await ShouldBeRefusedAsync(
            Transaction(id: 3, "Reversal", followUpOf: 1) + Entry(3, 'a', 10) + Entry(3, 'b', -10),
            PostgresErrorCodes.UniqueViolation);
    }

    /// <summary>To give the money back although the bank has paid it out would mean to pay twice.</summary>
    [Fact]
    public async Task A_withdrawal_is_paid_out_or_returned_and_never_both()
    {
        await RunAsync(Transaction(id: 2, "Withdrawal") + Entry(2, 'a', -10) + Entry(2, 'd', 10));
        await RunAsync(Transaction(id: 3, "Payout", followUpOf: 2) + Entry(3, 'd', -10) + Entry(3, 'e', 10));

        await ShouldBeRefusedAsync(
            Transaction(id: 4, "Return", followUpOf: 2) + Entry(4, 'd', -10) + Entry(4, 'a', 10),
            PostgresErrorCodes.UniqueViolation);
    }

    [Theory]
    [InlineData("Payout", null)]
    [InlineData("Return", null)]
    [InlineData("Withdrawal", 1)]
    public Task A_transaction_that_finishes_another_says_which_and_no_other_does(string type, int? followUpOf) =>
        ShouldBeRefusedAsync(
            Transaction(id: 2, type, followUpOf) + Entry(2, 'a', -10) + Entry(2, 'b', 10),
            PostgresErrorCodes.CheckViolation);

    [Theory]
    [InlineData("Settlement")]
    [InlineData("InTransit")]
    public async Task Every_supported_currency_has_the_accounts_that_it_needs(string kind)
    {
        await using var command = new NpgsqlCommand(
            "SELECT array_agg(currency) FROM accounts WHERE kind = $1", _connection)
        {
            Parameters = { new() { Value = kind } },
        };

        var currencies = (string[])(await command.ExecuteScalarAsync(Cancellation))!;

        currencies.ShouldBe(Currency.Supported.Select(currency => currency.Code), ignoreOrder: true);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    private static string Transaction(int id, string type = "Transfer", int? followUpOf = null) =>
        $"""
        INSERT INTO ledger_transactions (id, type, amount, currency, initiated_by, follow_up_of, posted_at)
        VALUES ('{Id(id)}', '{type}', 10, 'TRY', '{Id(1)}',
                {(followUpOf is { } original ? $"'{Id(original)}'" : "NULL")}, now());
        """;

    private static string Entry(int transactionId, char account, decimal amount) =>
        FormattableString.Invariant(
            $"""
            INSERT INTO ledger_entries (transaction_id, account_id, currency, amount, posted_at)
            VALUES ('{Id(transactionId)}', '00000000-0000-0000-0000-00000000000{account}', 'TRY', {amount}, now());
            """);

    private static string Id(int number) => $"00000000-0000-0000-0000-{number:000000000000}";

    /// <summary>Statements sent together form one transaction, so checks that run at commit see all of them.</summary>
    private async Task RunAsync(string statements)
    {
#pragma warning disable CA2100 // Test data only.
        await using var command = new NpgsqlCommand(statements, _connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync(Cancellation);
    }

    private async Task ShouldBeRefusedAsync(string statements, string sqlState)
    {
        var refusal = await Should.ThrowAsync<PostgresException>(() => RunAsync(statements));
        refusal.SqlState.ShouldBe(sqlState, refusal.MessageText);
    }
}
