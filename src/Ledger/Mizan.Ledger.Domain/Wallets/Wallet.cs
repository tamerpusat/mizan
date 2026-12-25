using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Users;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Wallets;

/// <summary>A customer's money in one currency. The balance can never go below zero.</summary>
public sealed class Wallet : LedgerAccount
{
    public const decimal DefaultDailyTransferLimit = 50_000m;

    private Wallet(
        Guid id,
        WalletNumber number,
        WalletOwner owner,
        Money balance,
        Money dailyTransferLimit,
        WalletStatus status,
        Guid? frozenForCase,
        DateTimeOffset? riskRequestedAt,
        DateTimeOffset openedAt)
        : base(id, balance.Currency)
    {
        Number = number;
        Owner = owner;
        Balance = balance;
        DailyTransferLimit = dailyTransferLimit;
        Status = status;
        FrozenForCase = frozenForCase;
        RiskRequestedAt = riskRequestedAt;
        OpenedAt = openedAt;
    }

    public WalletNumber Number { get; }

    public WalletOwner Owner { get; }

    public Money Balance { get; private set; }

    public Money DailyTransferLimit { get; }

    public WalletStatus Status { get; private set; }

    /// <summary>The case of the risk service that has frozen the wallet. Null if an operator has done it.</summary>
    public Guid? FrozenForCase { get; private set; }

    /// <summary>From when the latest request of the risk service is. Null if there has never been one.</summary>
    public DateTimeOffset? RiskRequestedAt { get; private set; }

    public DateTimeOffset OpenedAt { get; }

    public bool IsFrozen => Status == WalletStatus.Frozen;

    public WalletIdentity Identity => new(Id, Number, Owner);

    public static Wallet Open(User owner, Currency currency, DateTimeOffset now)
    {
        var opened = new Wallet(
            Guid.CreateVersion7(now),
            WalletNumber.Generate(),
            new WalletOwner(owner.Id, owner.FullName),
            Money.Zero(currency),
            Money.Of(DefaultDailyTransferLimit, currency),
            WalletStatus.Active,
            frozenForCase: null,
            riskRequestedAt: null,
            now);

        opened.Raise(new WalletOpened(Guid.CreateVersion7(now), now, opened.Identity, currency));
        return opened;
    }

    /// <summary>Rebuilds a stored wallet.</summary>
    public static Wallet Restore(
        Guid id,
        WalletNumber number,
        WalletOwner owner,
        Money balance,
        Money dailyTransferLimit,
        WalletStatus status,
        Guid? frozenForCase,
        DateTimeOffset? riskRequestedAt,
        DateTimeOffset openedAt) =>
        new(id, number, owner, balance, dailyTransferLimit, status, frozenForCase, riskRequestedAt, openedAt);

    public Result Freeze(DateTimeOffset now)
    {
        if (IsFrozen)
        {
            return WalletErrors.AlreadyFrozen;
        }

        Status = WalletStatus.Frozen;
        Raise(new WalletFrozen(Guid.CreateVersion7(now), now, Identity, Currency));
        return Result.Success();
    }

    public Result Unfreeze(DateTimeOffset now)
    {
        if (!IsFrozen)
        {
            return WalletErrors.NotFrozen;
        }

        Status = WalletStatus.Active;
        FrozenForCase = null;
        Raise(new WalletUnfrozen(Guid.CreateVersion7(now), now, Identity, Currency));
        return Result.Success();
    }

    /// <summary>
    /// Freezes the wallet for the risk service, or undoes that. What an operator has frozen stays frozen. Requests can
    /// overtake each other, so one that is older than the latest comes too late, and nothing happens.
    /// </summary>
    public void Follow(RiskRequest request, DateTimeOffset now)
    {
        if (request.MadeAt <= RiskRequestedAt)
        {
            return;
        }

        RiskRequestedAt = request.MadeAt;
        if (request.IsToFreeze && !IsFrozen)
        {
            Freeze(now);
            FrozenForCase = request.CaseId;
        }
        else if (!request.IsToFreeze && FrozenForCase == request.CaseId)
        {
            Unfreeze(now);
        }
    }

    internal override Result CanPost(Money change) =>
        Balance + change < Money.Zero(Currency) ? WalletErrors.InsufficientFunds : Result.Success();

    internal override Money? Post(Money change) => Balance += change;
}
