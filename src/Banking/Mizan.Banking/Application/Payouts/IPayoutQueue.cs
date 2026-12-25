using Mizan.Banking.Domain.Payouts;

namespace Mizan.Banking.Application.Payouts;

internal interface IPayoutQueue
{
    /// <summary>
    /// Finds the next payout about which the bank has to be asked, and keeps everybody else away from it until the given
    /// moment. So whoever gets it need not hold a lock while the bank is thinking.
    /// </summary>
    Task<QueuedPayout?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken);
}

/// <param name="Order">What the bank has to do.</param>
/// <param name="TraceParent">The trace in which somebody asked for the money.</param>
internal sealed record QueuedPayout(TransferOrder Order, string? TraceParent);
