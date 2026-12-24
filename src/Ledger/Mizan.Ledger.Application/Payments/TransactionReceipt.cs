using Mizan.Ledger.Domain.Transactions;

namespace Mizan.Ledger.Application.Payments;

public sealed record TransactionReceipt(
    Guid TransactionId, string Type, decimal Amount, string Currency, DateTimeOffset PostedAt)
{
    internal static TransactionReceipt For(LedgerTransaction transaction) => new(
        transaction.Id,
        transaction.Type.ToString(),
        transaction.Amount.Amount,
        transaction.Amount.Currency.Code,
        transaction.PostedAt);
}
