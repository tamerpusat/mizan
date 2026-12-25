using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>One leg of a transaction: how much a single account gained or lost.</summary>
/// <param name="Amount">Positive when the account gained money, negative when it lost money.</param>
/// <param name="BalanceAfter">Null for accounts that do not store a balance.</param>
public sealed record LedgerEntry(Guid AccountId, Money Amount, Money? BalanceAfter);
