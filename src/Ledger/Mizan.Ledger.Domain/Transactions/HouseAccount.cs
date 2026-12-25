using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>
/// An account that does not belong to a customer. Whenever money comes from outside or goes there, one of these is
/// touched, so storing its balance would make all of those payments queue for one row lock. The balance is summed from
/// the ledger when a report needs it instead.
/// </summary>
public abstract class HouseAccount : LedgerAccount
{
    private protected HouseAccount(Guid id, Currency currency)
        : base(id, currency)
    {
    }

    internal override Result CanPost(Money change) => Result.Success();

    internal override Money? Post(Money change) => null;
}

/// <summary>The outside world as the ledger sees it: the bank account that holds the money of all customers.</summary>
public sealed class SettlementAccount(Guid id, Currency currency) : HouseAccount(id, currency);

/// <summary>Money that has left a wallet, and that the bank has not paid out yet.</summary>
public sealed class InTransitAccount(Guid id, Currency currency) : HouseAccount(id, currency);

public sealed record HouseAccounts(SettlementAccount Settlement, InTransitAccount InTransit);
