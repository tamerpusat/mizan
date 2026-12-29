namespace Mizan.Banking.Application.Statements;

internal interface IStatementQueue
{
    /// <inheritdoc cref="BankDesk{TMatter,TAnswer}.ClaimNextAsync"/>
    Task<QueuedDay?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken);

    /// <summary>
    /// Finds those of the payments of which nobody here knows yet that they have been made. The bank has never said so,
    /// neither on its own nor when it was asked.
    /// </summary>
    Task<IReadOnlyList<UnreportedPayment>> FindUnreportedAsync(
        IReadOnlyCollection<Guid> references, CancellationToken cancellationToken);
}

/// <param name="Day">The day whose statement is missing.</param>
internal sealed record QueuedDay(DateOnly Day) : IBankMatter
{
    /// <summary>No customer has asked for it.</summary>
    public string? TraceParent => null;
}

/// <param name="Reference">Under which the bank knows it.</param>
/// <param name="IsTopUp">Whether a customer has paid, or was paid.</param>
internal sealed record UnreportedPayment(Guid Reference, bool IsTopUp);
