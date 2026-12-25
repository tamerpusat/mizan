using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.Application.Operations.GetRecentTransactions;
using Mizan.Ledger.Application.Operations.GetTrialBalance;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Mizan.UseCases.Messaging;
using static Mizan.Testing.Contract;

namespace Mizan.Ledger.IntegrationTests.Api;

/// <summary>What the ledger does when money goes to a bank, and what it needs to hear about that.</summary>
public sealed class WithdrawalTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    private static readonly Guid Withdrawal = new("71d4a000-0000-4000-8000-000000000006");

    private readonly Contract _contract = new(receiver: "ledger", sender: "banking");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Money_leaves_the_wallet_at_once_and_the_bank_gets_an_order()
    {
        var ayse = await api.NewCustomerAsync(balance: 100, name: "Ayşe Yılmaz");

        var id = await WithdrawAsync(ayse, 60);

        (await ayse.GetBalanceAsync()).ShouldBe(40);
        var line = (await ayse.GetStatementAsync()).Lines[0];
        (line.Type, line.Amount, line.Counterparty, line.Description, line.FollowUp)
            .ShouldBe(("Withdrawal", -60m, null, "TR33 … 1326", null));

        var order = await api.Banking.HearAsync<WithdrawalRequestedMessage>(about => about.TransactionId == id);
        (order.Amount, order.Currency, order.From.OwnerName, order.Iban)
            .ShouldBe((60m, "TRY", "Ayşe Yılmaz", "TR330006100519786457841326"));
    }

    [Fact]
    public async Task What_the_bank_has_paid_out_is_gone_for_good()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var id = await WithdrawAsync(ayse, 60);

        await FollowAsync<CompleteWithdrawalMessage>("a withdrawal that was paid out", new { transactionId = Id(Withdrawal) }, id);

        await api.Listener.HearAsync<WithdrawalCompletedMessage>(about => about.TransactionId == id);
        (await ayse.GetBalanceAsync()).ShouldBe(40);
        (await ayse.GetStatementAsync()).Lines[0].FollowUp.ShouldBe("Payout");
    }

    [Fact]
    public async Task What_the_bank_cannot_pay_out_is_back_in_the_wallet()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var id = await WithdrawAsync(ayse, 60);

        await FollowAsync<ReturnWithdrawalMessage>(
            "a withdrawal that could not be paid out",
            new { transactionId = Id(Withdrawal), reason = Text("AccountClosed") },
            id);

        var told = await api.Listener.HearAsync<WithdrawalReturnedMessage>(about => about.TransactionId == id);
        told.Reason.ShouldBe("AccountClosed");
        (await ayse.GetBalanceAsync()).ShouldBe(100);
        (await ayse.GetStatementAsync()).Lines.Take(2).Select(line => (line.Type, line.Amount, line.FollowUp))
            .ShouldBe([("Return", 60m, null), ("Withdrawal", -60m, "Return")]);
    }

    /// <summary>
    /// The second time it is either a repetition or a contradiction. Neither may move money: once it is certain that the
    /// bank has paid, the customer must not get it back as well. A repetition is nothing to worry about. A contradiction
    /// fails until somebody looks at it.
    /// </summary>
    [Fact]
    public async Task Whatever_comes_later_changes_nothing_any_more()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var id = await WithdrawAsync(ayse, 60);
        await CompleteAsync(id);
        await CompleteAsync(id);
        await ReturnAsync(id);

        await WaitUntilAllIsDoneAsync();

        (await ayse.GetBalanceAsync()).ShouldBe(40);
        (await FindTransactionsAsync(ayse)).Select(transaction => (transaction.Type, transaction.FollowUp))
            .ShouldBe([("Withdrawal", "Payout"), ("Deposit", null)]);
        (await FindFailedMessagesAsync(about: id)).ShouldBe([MessageNameAttribute.Of(typeof(ReturnWithdrawalMessage))]);
    }

    [Fact]
    public async Task What_is_on_its_way_shows_in_the_trial_balance()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var before = await GetTrialBalanceAsync();

        var paidOut = await WithdrawAsync(ayse, 30);
        var returned = await WithdrawAsync(ayse, 20);
        var meanwhile = await GetTrialBalanceAsync();
        await CompleteAsync(paidOut);
        await ReturnAsync(returned);
        await WaitUntilAllIsDoneAsync();
        var after = await GetTrialBalanceAsync();

        (meanwhile.InTransit - before.InTransit, meanwhile.WalletBalances - before.WalletBalances).ShouldBe((50m, -50m));
        (after.InTransit - before.InTransit, after.WalletBalances - before.WalletBalances).ShouldBe((0m, -30m));
        new[] { before, meanwhile, after }.ShouldAllBe(line => line.IsBalanced);
    }

    [Fact]
    public async Task Withdrawals_count_for_the_daily_limit_unless_they_come_back()
    {
        var ayse = await api.NewCustomerAsync(balance: 100_000);
        var paidOut = await WithdrawAsync(ayse, 30_000);
        var returned = await WithdrawAsync(ayse, 20_000);
        await (await ayse.WithdrawAsync(1)).ShouldBeRefusedAsync(
            HttpStatusCode.UnprocessableEntity, "Transfer.DailyLimitExceeded");
        await (await ayse.TransferAsync(await api.NewCustomerAsync(), 1)).ShouldBeRefusedAsync(
            HttpStatusCode.UnprocessableEntity, "Transfer.DailyLimitExceeded");

        await CompleteAsync(paidOut);
        await ReturnAsync(returned);
        await WaitUntilAllIsDoneAsync();

        await (await ayse.WithdrawAsync(20_000.01m)).ShouldBeRefusedAsync(
            HttpStatusCode.UnprocessableEntity, "Transfer.DailyLimitExceeded");
        (await ayse.WithdrawAsync(20_000)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Sending_the_same_withdrawal_again_pays_once()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => ayse.WithdrawAsync(60, idempotencyKey: key)));

        (await Task.WhenAll(responses.Select(response => response.ReadReceiptAsync()))).Distinct().Count().ShouldBe(1);
        (await ayse.GetBalanceAsync()).ShouldBe(40);
    }

    [Fact]
    public async Task Nobody_can_withdraw_from_someone_elses_wallet()
    {
        var victim = await api.NewCustomerAsync(balance: 100);
        var thief = await api.NewCustomerAsync();

        var response = await (thief with { WalletId = victim.WalletId }).WithdrawAsync(100);

        await response.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "Wallet.NotFound");
        (await victim.GetBalanceAsync()).ShouldBe(100);
    }

    [Fact]
    public async Task A_mistyped_account_is_caught_before_any_money_moves()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);

        var response = await ayse.WithdrawAsync(60, iban: "TR33 0006 1005 1978 6457 8413 27");

        await response.ShouldBeRefusedAsync(HttpStatusCode.BadRequest, "Validation.Failed");
        (await ayse.GetBalanceAsync()).ShouldBe(100);
    }

    [Fact]
    public async Task An_operator_cannot_give_back_what_the_bank_may_be_paying_out()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var id = await WithdrawAsync(ayse, 60);
        var backOffice = await api.SignInAsOperatorAsync();

        var response = await backOffice.PostAsJsonAsync(
            $"/api/v1/operations/transactions/{id}/reversal", new { Reason = "They asked for it" }, Cancellation);

        await response.ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Ledger.CannotReverseWithdrawal");
        (await ayse.GetBalanceAsync()).ShouldBe(40);
    }

    private static async Task<Guid> WithdrawAsync(Customer customer, decimal amount) =>
        (await (await customer.WithdrawAsync(amount)).ReadReceiptAsync()).TransactionId;

    private Task CompleteAsync(Guid withdrawal) =>
        RequestAsync<CompleteWithdrawalMessage>($$"""{ "transactionId": "{{withdrawal}}" }""");

    private Task ReturnAsync(Guid withdrawal) =>
        RequestAsync<ReturnWithdrawalMessage>($$"""{ "transactionId": "{{withdrawal}}", "reason": "AccountClosed" }""");

    private Task RequestAsync<T>(string body) =>
        api.ReceiveAsync(MessageNameAttribute.Of(typeof(T)), body, DateTimeOffset.UtcNow);

    /// <summary>In the contract, the withdrawal always has the same id. Here it gets the one of a withdrawal that exists.</summary>
    private Task FollowAsync<T>(string occasion, object content, Guid withdrawal) => _contract.NeedsAsync(
        occasion,
        MessageNameAttribute.Of(typeof(T)),
        content,
        (_, body) => RequestAsync<T>(body.Replace($"{Withdrawal}", $"{withdrawal}", StringComparison.Ordinal)));

    /// <summary>They are done one after the other. When another withdrawal is done, all earlier ones have had their chance.</summary>
    private async Task WaitUntilAllIsDoneAsync()
    {
        var witness = await WithdrawAsync(await api.NewCustomerAsync(balance: 1), 1);
        await CompleteAsync(witness);
        await api.Listener.HearAsync<WithdrawalCompletedMessage>(about => about.TransactionId == witness);
    }

    private async Task<IReadOnlyList<string>> FindFailedMessagesAsync(Guid about)
    {
        await using var scope = api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<DbSession>().QueryAsync<string>(
            "SELECT name FROM messaging.inbox WHERE attempts > 0 AND payload LIKE '%' || @About::text || '%'",
            new { About = about },
            Cancellation);
    }

    private async Task<TrialBalanceLine> GetTrialBalanceAsync() =>
        (await (await api.SignInAsOperatorAsync()).GetFromJsonAsync<TrialBalance>(
            "/api/v1/operations/trial-balance", Cancellation))!.Lines.Single(line => line.Currency == "TRY");

    private async Task<List<TransactionOverview>> FindTransactionsAsync(Customer customer) =>
        (await (await api.SignInAsOperatorAsync()).GetFromJsonAsync<List<TransactionOverview>>(
            $"/api/v1/operations/transactions?walletNumber={customer.WalletNumber}", Cancellation))!;
}
