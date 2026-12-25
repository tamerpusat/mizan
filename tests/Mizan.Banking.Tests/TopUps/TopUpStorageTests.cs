using Microsoft.Extensions.DependencyInjection;
using Mizan.Banking.Application.TopUps;
using Mizan.Banking.Domain;
using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Domain.Wallets;

namespace Mizan.Banking.Tests.TopUps;

/// <summary>How the payments of the customers are stored and shared.</summary>
public sealed class TopUpStorageTests(PostgresServer server) : BankQueueTests(server)
{
    private static readonly KnownWallet Wallet = new(Guid.NewGuid(), Guid.NewGuid(), Currency.Eur, IsFrozen: false);

    protected override TimeSpan Lease => TopUpDesk.TimeToAsk;

    [Fact]
    public async Task Everything_about_a_top_up_is_kept()
    {
        var startedAt = Clock.GetUtcNow();
        var id = await AddAsync();
        Clock.Advance(TimeSpan.FromMinutes(2));

        await ChangeAsync(id, topUp =>
        {
            (topUp.WalletId, topUp.OwnerId, topUp.Amount).ShouldBe((Wallet.Id, Wallet.OwnerId, Money.Of(60.25m, Currency.Eur)));
            (topUp.Status, topUp.StartedAt, topUp.NextStepAt, topUp.FinishedAt)
                .ShouldBe((TopUpStatus.Started, startedAt, startedAt, null));
            topUp.WaitLonger(Clock.GetUtcNow(), patience: TimeSpan.Zero);
        });
        await ChangeAsync(id, topUp =>
        {
            topUp.NextStepAt.ShouldBe(startedAt.AddMinutes(4));
            topUp.Learn(PaymentState.Paid, Clock.GetUtcNow(), patience: TimeSpan.Zero);
        });

        await ChangeAsync(id, topUp =>
            (topUp.Status, topUp.NextStepAt, topUp.FinishedAt).ShouldBe((TopUpStatus.Paid, null, Clock.GetUtcNow())));
    }

    [Fact]
    public async Task Nobody_asks_about_what_is_finished()
    {
        await ChangeAsync(await AddAsync(), topUp => topUp.Learn(PaymentState.Paid, Clock.GetUtcNow(), patience: TimeSpan.Zero));
        await ChangeAsync(await AddAsync(), topUp => topUp.Learn(PaymentState.Failed, Clock.GetUtcNow(), patience: TimeSpan.Zero));
        Clock.Advance(TimeSpan.FromDays(1));

        await InTransactionAsync(async services => (await ClaimAsync(services)).ShouldBeNull());
    }

    protected override async Task<Guid> AddAsync()
    {
        var topUp = TopUp.Start(Wallet, 60.25m, Clock.GetUtcNow(), patience: TimeSpan.Zero).Value;
        await InTransactionAsync(async services =>
        {
            await services.GetRequiredService<IWalletDirectory>().LearnAsync(Wallet, Clock.GetUtcNow(), Cancellation);
            await services.GetRequiredService<ITopUpRepository>().AddAsync(topUp, Cancellation);
        });
        return topUp.Id;
    }

    protected override async Task<Guid?> ClaimAsync(IServiceProvider services) =>
        (await services.GetRequiredService<ITopUpQueue>().ClaimNextAsync(
            Clock.GetUtcNow(), Clock.GetUtcNow() + Lease, Cancellation))?.Id;

    private Task ChangeAsync(Guid id, Action<TopUp> change) => InTransactionAsync(async services =>
    {
        var topUps = services.GetRequiredService<ITopUpRepository>();
        var topUp = (await topUps.GetForUpdateAsync(id, Cancellation))!;
        change(topUp);
        await topUps.UpdateAsync(topUp, Cancellation);
    });
}
