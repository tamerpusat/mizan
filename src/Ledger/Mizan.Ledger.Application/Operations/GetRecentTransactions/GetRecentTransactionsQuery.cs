using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.GetRecentTransactions;

/// <param name="WalletNumber">Limits the list to one wallet. Null lists the transactions of all customers.</param>
public sealed record GetRecentTransactionsQuery(int Limit, string? WalletNumber = null)
    : IQuery<IReadOnlyList<TransactionOverview>>;

/// <param name="FromNumber">Null when the money does not come from a wallet.</param>
/// <param name="ToNumber">Null when the money does not go to a wallet.</param>
/// <param name="FollowUp">What has become of it: "Reversal", "Payout" or "Return". Null if nothing has.</param>
public sealed record TransactionOverview(
    Guid TransactionId,
    string Type,
    decimal Amount,
    string Currency,
    string? FromNumber,
    string? ToNumber,
    string? Description,
    string? FollowUp,
    DateTimeOffset PostedAt);
