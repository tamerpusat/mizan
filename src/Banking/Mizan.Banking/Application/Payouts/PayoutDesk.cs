using System.Diagnostics;
using Mizan.Banking.Domain.Payouts;
using Mizan.UseCases;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Banking.Application.Payouts;

/// <summary>Takes one payout after the other to the bank.</summary>
internal sealed class PayoutDesk(
    IPayoutQueue queue,
    IPayoutRepository payouts,
    IBank bank,
    IUnitOfWork unitOfWork,
    PayoutTiming timing,
    TimeProvider clock)
{
    /// <summary>
    /// Whoever takes longer has probably died, and somebody else takes over. That does no harm if it is not true: the bank
    /// pays every order once.
    /// </summary>
    public static readonly TimeSpan TimeToAsk = TimeSpan.FromMinutes(1);

    /// <returns>False if there is nothing to do at the moment.</returns>
    public async Task<bool> ServeNextAsync(CancellationToken cancellationToken)
    {
        var next = await ClaimNextAsync(cancellationToken);
        if (next is null)
        {
            return false;
        }

        using var span = Telemetry.ContinueTrace(next.TraceParent, "order transfer", ActivityKind.Client);

        // Outside of any transaction. The bank can take its time, and nobody should have to wait for a lock or a
        // connection because of that.
        BankAnswer? answer;
        try
        {
            answer = await bank.OrderAsync(next.Order, cancellationToken);
        }
        catch (BankUnavailableException exception)
        {
            span?.SetStatus(ActivityStatusCode.Error, exception.Message);
            answer = null;
        }

        await RememberAsync(next.Order.Reference, answer, cancellationToken);
        return true;
    }

    private async Task<QueuedPayout?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var transaction = unitOfWork.Begin();
        var next = await queue.ClaimNextAsync(now, now + TimeToAsk, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return next;
    }

    private async Task RememberAsync(Guid id, BankAnswer? answer, CancellationToken cancellationToken)
    {
        await using var transaction = unitOfWork.Begin();

        // Only read now: while the bank was thinking, it may already have reported the outcome on its own.
        var payout = (await payouts.GetForUpdateAsync(id, cancellationToken))!;
        if (answer is null)
        {
            payout.WaitLonger(clock.GetUtcNow());
        }
        else
        {
            payout.Learn(answer, clock.GetUtcNow(), timing.AskAgainAfter);
        }

        await payouts.UpdateAsync(payout, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

/// <param name="AskAgainAfter">
/// How long the bank has to report the outcome of a transfer on its own. Its reports can get lost, so after that it is
/// asked.
/// </param>
internal sealed record PayoutTiming(TimeSpan AskAgainAfter);
