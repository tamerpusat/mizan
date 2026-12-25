using Mizan.Banking.Domain;
using Mizan.Banking.Domain.TopUps;
using Mizan.UseCases;

namespace Mizan.Banking.Application.TopUps;

/// <summary>Finds out whether customers have paid, if the bank does not say so on its own.</summary>
internal sealed class TopUpDesk(
    ITopUpQueue queue,
    ITopUpRepository topUps,
    IBank bank,
    IUnitOfWork unitOfWork,
    BankTiming timing,
    TimeProvider clock)
    : BankDesk<QueuedTopUp, PaymentState>(unitOfWork, clock)
{
    protected override Task<QueuedTopUp?> ClaimNextAsync(
        DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken) =>
        queue.ClaimNextAsync(now, until, cancellationToken);

    protected override Task<PaymentState> AskAsync(QueuedTopUp matter, CancellationToken cancellationToken) =>
        bank.FindPaymentAsync(matter.Id, cancellationToken);

    protected override Task RememberAsync(
        QueuedTopUp matter, PaymentState answer, CancellationToken cancellationToken) =>
        ChangeAsync(matter, topUp => topUp.Learn(answer, Now, timing.Patience), cancellationToken);

    protected override Task RememberSilenceAsync(QueuedTopUp matter, CancellationToken cancellationToken) =>
        ChangeAsync(matter, topUp => topUp.WaitLonger(Now, timing.Patience), cancellationToken);

    private async Task ChangeAsync(QueuedTopUp matter, Action<TopUp> change, CancellationToken cancellationToken)
    {
        var topUp = (await topUps.GetForUpdateAsync(matter.Id, cancellationToken))!;
        change(topUp);
        await topUps.UpdateAsync(topUp, cancellationToken);
    }
}
