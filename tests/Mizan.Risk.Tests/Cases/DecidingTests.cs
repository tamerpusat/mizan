using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Risk.Application.Messages;
using Mizan.Risk.Domain.Cases;
using Mizan.Risk.Domain.Rules;
using Mizan.Risk.Domain.Wallets;
using static Mizan.Risk.Tests.RiskApi;

namespace Mizan.Risk.Tests.Cases;

/// <summary>What happens when an operator decides about a case, and what if others are faster.</summary>
public sealed class DecidingTests(RiskApi api) : IClassFixture<RiskApi>
{
    private static readonly DateTimeOffset Morning = DateTimeOffset.UtcNow.AddHours(-3);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_wallet_that_turns_out_to_be_fine_can_be_used_again()
    {
        var can = NewWallet();
        var suspicion = await PassMoneyThroughAsync(can, Morning);

        (await api.DecideAsync(suspicion.Id, "dismiss")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await api.Ledger.HearAsync<UnfreezeWallet>(command => command.WalletId == can.WalletId))
            .CaseId.ShouldBe(suspicion.Id);
        (await api.GetCasesAsync(can)).ShouldBeEmpty();
    }

    /// <summary>Otherwise the next payment, however small, would raise the same suspicion again.</summary>
    [Fact]
    public async Task What_somebody_has_looked_at_does_not_count_again()
    {
        var can = NewWallet();
        var first = await PassMoneyThroughAsync(can, Morning);
        await api.DecideAsync(first.Id, "dismiss");

        await api.HearAboutTransferAsync(can, NewWallet(), 1, Morning.AddMinutes(20));
        await api.ShouldNotBeSuspiciousAsync(can);

        var second = await PassMoneyThroughAsync(can, Morning.AddMinutes(30));
        second.Id.ShouldNotBe(first.Id);
        second.Received.ShouldBe(15_000);
    }

    [Fact]
    public async Task Confirming_freezes_a_wallet_that_could_still_be_used()
    {
        var ayse = NewWallet();
        for (var hour = 0; hour < 3; hour++)
        {
            await api.HearAboutTransferAsync(ayse, NewWallet(), 9_500, Morning.AddHours(hour));
        }

        var suspicion = await api.WaitForCaseAsync(ayse);
        (await api.DecideAsync(suspicion.Id, "confirm")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await api.Ledger.HearAsync<FreezeWallet>(command => command.WalletId == ayse.WalletId))
            .CaseId.ShouldBe(suspicion.Id);
        (await api.GetCasesAsync(ayse)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Nobody_can_decide_twice_or_about_nothing()
    {
        var suspicion = await PassMoneyThroughAsync(NewWallet(), Morning);

        var decisions = await Task.WhenAll(
            api.DecideAsync(suspicion.Id, "confirm"), api.DecideAsync(suspicion.Id, "dismiss"));

        decisions.Select(response => response.StatusCode)
            .ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.Conflict], ignoreOrder: true);
        await decisions.Single(response => response.StatusCode == HttpStatusCode.Conflict)
            .ShouldBeRefusedAsync(HttpStatusCode.Conflict, "Case.AlreadyDecided");
        await (await api.DecideAsync(Guid.NewGuid(), "dismiss")).ShouldBeRefusedAsync(HttpStatusCode.NotFound, "Case.NotFound");
    }

    /// <summary>
    /// The operator dismisses a case that is not urgent, while a message makes it urgent and freezes the wallet. If the
    /// decision did not notice, nobody would ever undo that.
    /// </summary>
    [Fact]
    public async Task A_decision_waits_for_a_message_that_makes_the_case_worse()
    {
        var can = NewWallet();
        await using var scope = api.Services.CreateAsyncScope();
        var cases = scope.ServiceProvider.GetRequiredService<ICaseRepository>();
        var suspicion = RiskCase.Open(
            can.WalletId, new Finding(Pattern.ManySenders, IsUrgent: false, 10_000, Sent: null, Count: 10), Morning);
        await using (var earlier = Begin(scope))
        {
            await RecordAsync(scope, NewWallet(), can, 10_000);
            await cases.AddAsync(suspicion, Cancellation);
            await earlier.CommitAsync(Cancellation);
        }

        await using var message = Begin(scope);
        await RecordAsync(scope, can, NewWallet(), 10_000);
        var decision = api.DecideAsync(suspicion.Id, "dismiss");
        await ShouldWaitAsync(decision);
        suspicion.Add(new Finding(Pattern.PassThrough, IsUrgent: true, 10_000, 10_000, Count: null), Morning).ShouldBeTrue();
        await cases.UpdateAsync(suspicion, Cancellation);
        await message.CommitAsync(Cancellation);

        (await decision).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await api.Ledger.HearAsync<UnfreezeWallet>(command => command.WalletId == can.WalletId))
            .CaseId.ShouldBe(suspicion.Id);
    }

    /// <summary>Two instances deal with one message each. If they did not wait, each would only see its own.</summary>
    [Fact]
    public async Task Two_transfers_of_a_wallet_at_the_same_moment_do_not_miss_each_other()
    {
        var can = NewWallet();
        await using var one = api.Services.CreateAsyncScope();
        await using var other = api.Services.CreateAsyncScope();
        await using (var earlier = Begin(one))
        {
            await RecordAsync(one, NewWallet(), can, 1);
            await earlier.CommitAsync(Cancellation);
        }

        await using var first = Begin(one);
        await RecordAsync(one, NewWallet(), can, 15_000);
        await using var second = Begin(other);
        var waiting = RecordAsync(other, can, NewWallet(), 14_900);
        await ShouldWaitAsync(waiting);
        await first.CommitAsync(Cancellation);

        var activity = (await waiting).Single(wallet => wallet.WalletId == can.WalletId);
        (activity.ReceivedInAnHour, activity.SentInAnHour).ShouldBe((15_001m, 14_900m));
    }

    [Fact]
    public void Nothing_can_be_read_without_signing_in() =>
        api.Services.GetEndpointsWithoutSignIn().ShouldBe(["/health/live", "/health/ready"], ignoreOrder: true);

    [Fact]
    public async Task Customers_do_not_learn_who_is_suspicious()
    {
        var customer = api.CreateClientFor(Guid.NewGuid());

        (await customer.GetAsync("/api/v1/risk/cases", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await customer.PostAsync($"/api/v1/risk/cases/{Guid.NewGuid()}/dismiss", content: null, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static DbTransactionScope Begin(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<DbSession>().Begin();

    private static Task<IReadOnlyList<WalletActivity>> RecordAsync(
        AsyncServiceScope scope, WalletInMessage from, WalletInMessage to, decimal amount) =>
        scope.ServiceProvider.GetRequiredService<IWalletRepository>().RecordAsync(
            new Transfer(Guid.NewGuid(), amount, "TRY", Known(from), Known(to), Morning),
            largeAmount: 10_000,
            almostLargeAmount: 9_000,
            Cancellation);

    private static KnownWallet Known(WalletInMessage wallet) => new(wallet.WalletId, wallet.WalletNumber, wallet.OwnerName);

    private static async Task ShouldWaitAsync(Task task) =>
        (await Task.WhenAny(task, Task.Delay(TimeSpan.FromMilliseconds(500), Cancellation))).ShouldNotBe(task);

    private async Task<Application.GetOpenCases.CaseOverview> PassMoneyThroughAsync(WalletInMessage wallet, DateTimeOffset time)
    {
        await api.HearAboutTransferAsync(NewWallet(), wallet, 15_000, time);
        await api.HearAboutTransferAsync(wallet, NewWallet(), 14_900, time.AddMinutes(1));
        return await api.WaitForCaseAsync(wallet);
    }
}
