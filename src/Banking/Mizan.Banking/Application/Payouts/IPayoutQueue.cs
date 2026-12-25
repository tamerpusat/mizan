using Mizan.Banking.Domain.Payouts;

namespace Mizan.Banking.Application.Payouts;

internal interface IPayoutQueue
{
    /// <inheritdoc cref="BankDesk{TMatter,TAnswer}.ClaimNextAsync"/>
    Task<QueuedPayout?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken);
}

/// <param name="Order">What the bank has to do.</param>
/// <param name="TraceParent">The trace in which a customer has asked for the money.</param>
internal sealed record QueuedPayout(TransferOrder Order, string? TraceParent) : IBankMatter;
