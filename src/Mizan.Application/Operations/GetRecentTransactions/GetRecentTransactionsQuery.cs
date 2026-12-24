using Mizan.Application.Abstractions.Messaging;

namespace Mizan.Application.Operations.GetRecentTransactions;

/// <param name="WalletNumber">Limits the list to one wallet. Null lists the transactions of all customers.</param>
public sealed record GetRecentTransactionsQuery(int Limit, string? WalletNumber = null)
    : IQuery<IReadOnlyList<TransactionOverview>>;

/// <param name="FromNumber">Null when the money came from or went to the outside world.</param>
public sealed record TransactionOverview(
    Guid TransactionId,
    string Type,
    decimal Amount,
    string Currency,
    string? FromNumber,
    string? ToNumber,
    string? Description,
    bool IsReversed,
    DateTimeOffset PostedAt);
