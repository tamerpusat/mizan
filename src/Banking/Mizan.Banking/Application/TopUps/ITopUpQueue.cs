namespace Mizan.Banking.Application.TopUps;

internal interface ITopUpQueue
{
    /// <inheritdoc cref="BankDesk{TMatter,TAnswer}.ClaimNextAsync"/>
    Task<QueuedTopUp?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken);
}

/// <param name="Id">Under this one the bank knows the payment.</param>
/// <param name="TraceParent">The trace in which the customer has started it.</param>
internal sealed record QueuedTopUp(Guid Id, string? TraceParent) : IBankMatter;
