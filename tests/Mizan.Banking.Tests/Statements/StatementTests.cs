using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Application.TopUps.GetTopUp;
using Mizan.Banking.Application.TopUps.StartTopUp;
using Mizan.Banking.Domain.Statements;
using static Mizan.Banking.Tests.Statements.Camt053;

namespace Mizan.Banking.Tests.Statements;

/// <summary>From the wish of an operator to what the ledger hears. The night does the same without being asked.</summary>
public sealed class StatementTests(BankingApi api, FakeBank bank) : IClassFixture<BankingApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task What_the_bank_has_booked_is_passed_on_to_the_ledger()
    {
        var reference = Guid.NewGuid();
        Entry[] entries = [new(250.75m, $"{reference:N}"), new(-25, Text: "Account fee")];
        var until = Now();

        await AskAsync(until, entries);

        var statement = await api.Ledger.HearAsync<RecordStatement>(statement => statement.Until == until);
        (statement.Currency, statement.LinesInAll).ShouldBe(("TRY", 2));
        statement.Lines.Select(line => (line.Id, line.Reference, line.Amount, line.Text)).ShouldBe(
            [(entries[0].Id, reference, 250.75m, null), (entries[1].Id, null, -25, "Account fee")]);
        bank.StatementsAskedForBy(api.BankKey)[^1]
            .ShouldBe(DateOnly.FromDateTime(until.ToOffset(TimeSpan.FromHours(3)).DateTime));
    }

    /// <summary>
    /// The bank has got the money. It has not said so, and whoever asks is told that nothing has happened. But it is in its
    /// books, so the customer gets it.
    /// </summary>
    [Fact]
    public async Task What_the_bank_has_never_reported_is_found_on_its_statement()
    {
        var wallet = await api.HearAboutWalletAsync();
        var started = await StartTopUpAsync(wallet, 250.75m);
        var iban = BankingApi.NewIban();
        var withdrawal = await api.HearAboutWithdrawalAsync(iban);
        await Eventually.GetAsync(() => Task.FromResult(bank.OrdersFor(iban)), orders => orders.Count > 0);

        await AskAsync(Now(), new Entry(250.75m, $"{started.Id:N}"), new Entry(-60, $"{withdrawal:N}"));

        await api.Ledger.HearAsync<DepositMoney>(command => command.TopUpId == started.Id);
        await api.HearThatItIsPaidOutAsync(withdrawal);
    }

    /// <summary>It has come, and the bank has taken it back on the same day. Nobody has ever heard of it, and nobody has to.</summary>
    [Fact]
    public async Task Money_that_did_not_stay_is_not_booked()
    {
        var wallet = await api.HearAboutWalletAsync();
        var (gone, there) = (await StartTopUpAsync(wallet, 10), await StartTopUpAsync(wallet, 20));

        await AskAsync(
            Now(), new Entry(10, $"{gone.Id:N}"), new Entry(-10, $"{gone.Id:N}"), new Entry(20, $"{there.Id:N}"));

        await api.Ledger.HearAsync<DepositMoney>(command => command.TopUpId == there.Id);
        (await api.CreateClientFor(wallet.OwnerId).GetFromJsonAsync<TopUpOverview>($"/api/v1/top-ups/{gone.Id}", Cancellation))!
            .Status.ShouldBe("Started");
    }

    /// <summary>Nobody learns anything from a statement in which something is missing, and nothing happens because of it.</summary>
    [Fact]
    public async Task A_statement_that_cannot_be_right_is_not_passed_on()
    {
        var asked = bank.StatementsAskedForBy(api.BankKey).Count;
        var wrong = Now();
        WillAnswer(Camt053.Write(wrong, [new Entry(10)], closing: 999));
        await RequestAsync();
        await Eventually.GetAsync(
            () => Task.FromResult(bank.StatementsAskedForBy(api.BankKey).Count), count => count > asked);

        // Not at once, because it takes the bank some time to notice and to make a new one.
        await Eventually.GetAsync(GetNextQuestionAsync, time => time > wrong.AddMinutes(4));

        var right = Now();
        await AskAsync(right, new Entry(10));

        await api.Ledger.HearAsync<RecordStatement>(statement => statement.Until == right);
        api.Ledger.HasHeard<RecordStatement>(statement => statement.Until == wrong).ShouldBeFalse();
    }

    [Fact]
    public async Task Customers_cannot_ask_for_the_statement()
    {
        var response = await api.CreateClientFor(Guid.NewGuid()).PostAsync("/api/v1/bank/statement", content: null, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    /// <summary>The clock of a statement has fewer digits than that of .NET.</summary>
    private static DateTimeOffset Now() => DateTimeOffset.FromUnixTimeMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

    private async Task AskAsync(DateTimeOffset until, params Entry[] entries)
    {
        WillAnswer(Camt053.Write(until, entries));
        await RequestAsync();
    }

    private void WillAnswer(string statement) =>
        bank.WillAnswer(api.BankKey, FakeBank.Write(HttpStatusCode.OK, statement));

    private async Task<DateTimeOffset?> GetNextQuestionAsync()
    {
        await using var scope = api.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IBankDays>().GetCurrentForUpdateAsync(Cancellation)).NextStepAt;
    }

    private async Task RequestAsync() =>
        (await api.CreateClientFor(Guid.NewGuid(), role: "Operator").PostAsync("/api/v1/bank/statement", content: null, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.Accepted);

    private async Task<StartedTopUp> StartTopUpAsync(TestWallet wallet, decimal amount) =>
        (await (await api.StartTopUpAsync(wallet, amount)).Content
            .ReadFromJsonAsync<StartedTopUp>(JsonSerializerOptions.Web, Cancellation))!;
}
