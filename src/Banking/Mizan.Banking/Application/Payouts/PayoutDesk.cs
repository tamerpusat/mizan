using Mizan.Banking.Domain;
using Mizan.Banking.Domain.Payouts;
using Mizan.UseCases;

namespace Mizan.Banking.Application.Payouts;

/// <summary>Has money paid out, and finds out what has become of it.</summary>
internal sealed class PayoutDesk(
    IPayoutQueue queue,
    IPayoutRepository payouts,
    IBank bank,
    IUnitOfWork unitOfWork,
    BankTiming timing,
    TimeProvider clock)
    : BankDesk<QueuedPayout, BankAnswer>(unitOfWork, clock)
{
    protected override Task<QueuedPayout?> ClaimNextAsync(
        DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken) =>
        queue.ClaimNextAsync(now, until, cancellationToken);

    protected override Task<BankAnswer> AskAsync(QueuedPayout matter, CancellationToken cancellationToken) =>
        bank.OrderAsync(matter.Order, cancellationToken);

    protected override Task RememberAsync(
        QueuedPayout matter, BankAnswer answer, CancellationToken cancellationToken) =>
        ChangeAsync(matter, payout => payout.Learn(answer, Now, timing.Patience), cancellationToken);

    protected override Task RememberSilenceAsync(QueuedPayout matter, CancellationToken cancellationToken) =>
        ChangeAsync(matter, payout => payout.WaitLonger(Now), cancellationToken);

    private async Task ChangeAsync(QueuedPayout matter, Action<Payout> change, CancellationToken cancellationToken)
    {
        var payout = (await payouts.GetForUpdateAsync(matter.Order.Reference, cancellationToken))!;
        change(payout);
        await payouts.UpdateAsync(payout, cancellationToken);
    }
}
