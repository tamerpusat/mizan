using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>
/// The outside world as the ledger sees it: the bank account that customer deposits arrive in.
/// Every deposit touches it, so storing its balance would make all deposits queue for one row lock.
/// The balance is summed from the ledger when a report needs it instead.
/// </summary>
public sealed class SettlementAccount(Guid id, Currency currency) : LedgerAccount(id, currency)
{
    internal override Result CanPost(Money change) => Result.Success();

    internal override Money? Post(Money change) => null;
}
