using System.Net.Http.Json;
using System.Text.Json;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.Application.Operations.CompareWithBank;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Npgsql;
using static Mizan.Testing.Contract;

namespace Mizan.Ledger.IntegrationTests.Api;

/// <summary>
/// The books can be in perfect order and still be wrong. So the ledger is compared with what the bank says, payment by
/// payment.
/// </summary>
public sealed class BankComparisonTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    private const string Command = "ledger.commands.record-statement.v1";
    private const string Bank = "/api/v1/operations/bank";

    private readonly Contract _contract = new(receiver: "ledger", sender: "banking");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task What_stands_in_both_books_needs_no_attention()
    {
        var ayse = await api.NewCustomerAsync(name: "Ayşe Yılmaz");
        var deposit = await api.DepositAsync(ayse, 250.75m);
        var withdrawal = (await (await ayse.WithdrawAsync(100)).ReadReceiptAsync()).TransactionId;
        await api.ReceiveAsync(
            "ledger.commands.complete-withdrawal.v1", $$"""{ "transactionId": "{{withdrawal}}" }""", DateTimeOffset.UtcNow);
        await api.Listener.HearAsync<WithdrawalCompletedMessage>(about => about.TransactionId == withdrawal);
        var before = await CompareAsync();

        await HearStatementAsync(Line(deposit, 250.75m), Line(withdrawal, -100));

        var after = await CompareAsync();
        after.Differences.Select(difference => difference.Reference).ShouldNotContain(deposit);
        after.Differences.Select(difference => difference.Reference).ShouldNotContain(withdrawal);
        (Lira(after).AtBank - Lira(before).AtBank).ShouldBe(150.75m);
    }

    /// <summary>The bank has said that it has the money. Its books say something else, and those count.</summary>
    [Fact]
    public async Task Money_that_the_bank_does_not_have_can_be_taken_back()
    {
        var ayse = await api.NewCustomerAsync(balance: 40, name: "Ayşe Yılmaz");
        var deposit = await api.DepositAsync(ayse, 60);
        await HearStatementAsync();

        var difference = (await FindAsync(deposit)).ShouldNotBeNull();
        (difference.AtBank, difference.InLedger, difference.Currency).ShouldBe((0, 60, "TRY"));
        (difference.WalletNumber, difference.OwnerName).ShouldBe((ayse.WalletNumber, "Ayşe Yılmaz"));
        difference.IsMissingAtBank.ShouldBeTrue();

        var taken = await (await TakeBackAsync(deposit)).ReadReceiptAsync();

        (await ayse.GetBalanceAsync()).ShouldBe(40);
        var line = (await ayse.GetStatementAsync()).Lines[0];
        (line.Type, line.Description, line.Amount).ShouldBe(("Reversal", "It has never come", -60));
        (await FindAsync(deposit)).ShouldBeNull();
        var told = await api.Listener.HearAsync<DepositTakenBackMessage>(about => about.TransactionId == taken.TransactionId);
        (told.Amount, told.Currency, told.From.WalletId).ShouldBe((60, "TRY", ayse.WalletId));
    }

    /// <summary>Banks can take money back that has already come, for example if somebody has paid with a stolen card.</summary>
    [Fact]
    public async Task Money_that_has_left_the_bank_again_is_missing_too()
    {
        var ayse = await api.NewCustomerAsync();
        var deposit = await api.DepositAsync(ayse, 60);
        await HearStatementAsync(Line(deposit, 60));
        await (await TakeBackAsync(deposit)).ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Bank.NotMissing");

        await HearStatementAsync(Line(deposit, -60, text: "Chargeback"));

        (await FindAsync(deposit)).ShouldNotBeNull().Text.ShouldBe("Chargeback");
        (await TakeBackAsync(deposit)).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await ayse.GetBalanceAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task What_has_been_spent_already_cannot_be_taken_back()
    {
        var ayse = await api.NewCustomerAsync();
        var deposit = await api.DepositAsync(ayse, 60);
        await ayse.TransferAsync(await api.NewCustomerAsync(), 50);
        await HearStatementAsync();

        await (await TakeBackAsync(deposit)).ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.InsufficientFunds");
    }

    /// <summary>
    /// Whoever can write into the database can also do it properly: with both entries, and with the right balance. So the
    /// trial balance finds nothing wrong. Only the bank knows better.
    /// </summary>
    [Fact]
    public async Task Money_that_somebody_has_booked_for_themselves_is_found()
    {
        var thief = await api.NewCustomerAsync(name: "Can Aydın");
        var forged = Guid.NewGuid();
        await using (var connection = new NpgsqlConnection(api.ConnectionString))
        {
            await connection.OpenAsync(Cancellation);
            await using var forgery = new NpgsqlCommand(
                """
                INSERT INTO ledger_transactions (id, type, amount, currency, initiated_by, posted_at)
                SELECT @Id, 'Deposit', 5000, 'TRY', owner_id, now() FROM accounts WHERE id = @Wallet;
                INSERT INTO ledger_entries (transaction_id, account_id, currency, amount, balance_after, posted_at)
                SELECT @Id, id, 'TRY', -5000, NULL, now() FROM accounts WHERE kind = 'Settlement' AND currency = 'TRY'
                UNION ALL
                SELECT @Id, @Wallet, 'TRY', 5000, 5000, now();
                UPDATE accounts SET balance = 5000 WHERE id = @Wallet;
                """,
                connection);
            forgery.Parameters.AddWithValue("Id", forged);
            forgery.Parameters.AddWithValue("Wallet", thief.WalletId);
            await forgery.ExecuteNonQueryAsync(Cancellation);
        }

        await HearStatementAsync();

        (await (await api.SignInAsOperatorAsync()).GetFromJsonAsync<JsonElement>("/api/v1/operations/trial-balance", Cancellation))
            .GetProperty("isBalanced").GetBoolean().ShouldBeTrue();
        var difference = (await FindAsync(forged)).ShouldNotBeNull();
        (difference.InLedger, difference.AtBank, difference.OwnerName).ShouldBe((5000, 0, "Can Aydın"));
    }

    [Fact]
    public async Task What_the_bank_has_booked_on_its_own_is_shown_with_what_it_says_about_it()
    {
        var (fee, strange) = (Guid.NewGuid(), Guid.NewGuid());

        await HearStatementAsync(
            Line(reference: null, -25, text: $"Account fee {fee}"), Line(strange, 80, text: "Rent for January"));

        var differences = (await CompareAsync()).Differences;
        var ofFee = differences.Where(difference => difference.Text == $"Account fee {fee}").ShouldHaveSingleItem();
        (ofFee.AtBank, ofFee.InLedger, ofFee.WalletNumber, ofFee.IsMissingAtBank).ShouldBe((-25, 0, null, false));
        differences.Where(difference => difference.Reference == strange).ShouldHaveSingleItem().AtBank.ShouldBe(80);
    }

    /// <summary>Nobody has lost money because of that but us, and nobody would notice.</summary>
    [Fact]
    public async Task A_bank_that_does_the_same_thing_twice_is_caught()
    {
        var ayse = await api.NewCustomerAsync();
        var deposit = await api.DepositAsync(ayse, 60);

        await HearStatementAsync(Line(deposit, 60), Line(deposit, 60));

        var difference = (await FindAsync(deposit)).ShouldNotBeNull();
        (difference.AtBank, difference.InLedger, difference.IsMissingAtBank).ShouldBe((120, 60, false));
        await (await TakeBackAsync(deposit)).ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Bank.NotMissing");
    }

    /// <summary>A statement of the day so far is followed by one of the whole day, on which everything stands again.</summary>
    [Fact]
    public async Task What_the_bank_says_again_changes_nothing()
    {
        var ayse = await api.NewCustomerAsync();
        var line = Line(await api.DepositAsync(ayse, 60), 60);
        await HearStatementAsync(line);
        var (before, lines) = (Lira(await CompareAsync()), await CountLinesAsync());

        var now = DateTimeOffset.UtcNow;
        await SendStatementAsync(now, lines, line, line);
        await WaitUntilKnownAsync(now);

        Lira(await CompareAsync()).AtBank.ShouldBe(before.AtBank);
        (await CountLinesAsync()).ShouldBe(lines);
    }

    /// <summary>
    /// A long statement comes in parts, and messages can overtake each other. What stands on a part that has not arrived yet
    /// would seem to be missing at the bank, and somebody could take it back from the customer.
    /// </summary>
    [Fact]
    public async Task Nobody_can_say_what_is_missing_before_everything_has_arrived()
    {
        var ayse = await api.NewCustomerAsync();
        var (late, early, missing) =
            (await api.DepositAsync(ayse, 60), await api.DepositAsync(ayse, 40), await api.DepositAsync(ayse, 5));
        var before = Lira(await CompareAsync());
        var (now, linesInAll) = (DateTimeOffset.UtcNow, await CountLinesAsync() + 2);

        await SendStatementAsync(now, linesInAll, Line(early, 40));

        var partly = await Eventually.GetAsync(
            CompareAsync, comparison => Lira(comparison).AtBank == before.AtBank + 40);
        Lira(partly).KnownUntil.ShouldBe(before.KnownUntil);
        partly.Differences.Select(difference => difference.Reference).ShouldNotContain(late);
        partly.Differences.Select(difference => difference.Reference).ShouldNotContain(missing);
        await (await TakeBackAsync(late)).ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Bank.NotMissing");

        // An older statement brings the rest. How far everything is known then is still what the newest one has said.
        await SendStatementAsync(now.AddHours(-1), linesInAll - 1, Line(late, 60));
        await WaitUntilKnownAsync(now);

        var differences = (await CompareAsync()).Differences.Select(difference => difference.Reference).ToList();
        differences.ShouldNotContain(late);
        differences.ShouldNotContain(early);
        differences.ShouldContain(missing);
    }

    /// <summary>The bank cannot have written down yesterday what has happened today.</summary>
    [Fact]
    public async Task What_is_newer_than_the_statement_is_not_missed_on_it()
    {
        var ayse = await api.NewCustomerAsync();
        var before = DateTimeOffset.UtcNow;
        var deposit = await api.DepositAsync(ayse, 60);

        await SendStatementAsync(before, await CountLinesAsync());
        await WaitUntilKnownAsync(before);
        (await FindAsync(deposit)).ShouldBeNull();

        await HearStatementAsync();
        (await FindAsync(deposit)).ShouldNotBeNull();
    }

    [Fact]
    public async Task What_somebody_has_found_out_stays_next_to_the_difference_until_the_amounts_change()
    {
        var ayse = await api.NewCustomerAsync();
        var deposit = await api.DepositAsync(ayse, 60);
        await HearStatementAsync(Line(deposit, 50));
        (await FindAsync(deposit)).ShouldNotBeNull().Note.ShouldBeNull();

        await (await ExplainAsync(deposit, " ")).ShouldBeRefusedAsync(HttpStatusCode.BadRequest, "Validation.Failed");
        (await ExplainAsync(deposit, "The rest comes tomorrow")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ExplainAsync(deposit, " The rest comes on Monday ")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await FindAsync(deposit)).ShouldNotBeNull().Note.ShouldBe("The rest comes on Monday");

        await HearStatementAsync(Line(deposit, 5));
        (await FindAsync(deposit)).ShouldNotBeNull().Note.ShouldBeNull();

        await HearStatementAsync(Line(deposit, 5));
        (await FindAsync(deposit)).ShouldBeNull();
        await (await ExplainAsync(deposit, "Too late")).ShouldBeRefusedAsync(HttpStatusCode.NotFound, "Bank.NoDifference");
    }

    [Fact]
    public async Task The_statement_that_the_ledger_needs_from_the_service_for_the_banks()
    {
        var line = new
        {
            id = Text("01a2ad7e259c7dedaf2c9fd59077e5dd"),
            reference = Id(new("70b0b000-0000-4000-8000-000000000018")),
            amount = Amount(250.75m),
            bookedAt = Time(new(2026, 1, 15, 9, 30, 0, TimeSpan.Zero)),
        };

        await _contract.NeedsAsync(
            "a statement of the bank",
            Command,
            new
            {
                currency = Currency("GBP"),
                until = Time(new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero)),
                linesInAll = Count(1),
                lines = ListOf(line),
            },
            (name, body) => api.ReceiveAsync(name, body, DateTimeOffset.UtcNow));

        var comparison = await Eventually.GetAsync(
            CompareAsync, comparison => Account(comparison, "GBP").KnownUntil?.Year == 2100);
        Account(comparison, "GBP").KnownUntil.ShouldBe(new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    private static BankAccountOverview Lira(BankComparison comparison) => Account(comparison, "TRY");

    private static BankAccountOverview Account(BankComparison comparison, string currency) =>
        comparison.Accounts.Single(account => account.Currency == currency);

    private static object Line(Guid? reference, decimal amount, string? text = null) =>
        new { Id = $"{Guid.NewGuid():N}", Reference = reference, Amount = amount, BookedAt = DateTimeOffset.UtcNow, Text = text };

    /// <summary>The bank says what it has booked until now, and this waits until the ledger knows it.</summary>
    private async Task HearStatementAsync(params object[] lines)
    {
        var now = DateTimeOffset.UtcNow;
        await SendStatementAsync(now, await CountLinesAsync() + lines.Length, lines);
        await WaitUntilKnownAsync(now);
    }

    private Task SendStatementAsync(DateTimeOffset until, long linesInAll, params object[] lines) => api.ReceiveAsync(
        Command,
        JsonSerializer.Serialize(
            new { Currency = "TRY", Until = until, LinesInAll = linesInAll, Lines = lines }, JsonSerializerOptions.Web),
        DateTimeOffset.UtcNow);

    /// <summary>The database keeps six digits of a second, and .NET has seven.</summary>
    private async Task WaitUntilKnownAsync(DateTimeOffset until) => await Eventually.GetAsync(
        CompareAsync, comparison => Lira(comparison).KnownUntil >= until.AddMilliseconds(-1));

    /// <summary>The service for the banks knows it, because it has sent them.</summary>
    private async Task<long> CountLinesAsync()
    {
        await using var connection = new NpgsqlConnection(api.ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var command = new NpgsqlCommand("SELECT lines FROM bank_accounts WHERE currency = 'TRY'", connection);
        return (long)(await command.ExecuteScalarAsync(Cancellation))!;
    }

    private async Task<BankComparison> CompareAsync() =>
        (await (await api.SignInAsOperatorAsync()).GetFromJsonAsync<BankComparison>(Bank, Cancellation))!;

    private async Task<DifferenceOverview?> FindAsync(Guid reference) =>
        (await CompareAsync()).Differences.SingleOrDefault(difference => difference.Reference == reference);

    private async Task<HttpResponseMessage> TakeBackAsync(Guid deposit) =>
        await (await api.SignInAsOperatorAsync()).PostAsJsonAsync(
            $"/api/v1/operations/transactions/{deposit}/reversal", new { Reason = "It has never come" }, Cancellation);

    private async Task<HttpResponseMessage> ExplainAsync(Guid reference, string note) =>
        await (await api.SignInAsOperatorAsync()).PostAsJsonAsync(
            $"{Bank}/differences/{reference}/explanation", new { Note = note }, Cancellation);
}
