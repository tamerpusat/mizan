using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>
/// Something money can be posted to. Only a <see cref="LedgerTransaction"/> can post, which is what
/// guarantees that no balance ever changes without ledger entries to explain it.
/// </summary>
public abstract class LedgerAccount : AggregateRoot
{
    private protected LedgerAccount(Guid id, Currency currency)
        : base(id) => Currency = currency;

    public Currency Currency { get; }

    /// <summary>Tells whether the account can take the change. Does not modify anything.</summary>
    internal abstract Result CanPost(Money change);

    /// <summary>Applies a change that <see cref="CanPost"/> has accepted.</summary>
    /// <returns>The new balance, or null if this account does not store one.</returns>
    internal abstract Money? Post(Money change);
}
