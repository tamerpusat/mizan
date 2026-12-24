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
        DateTimeOffset openedAt)
        : base(id, balance.Currency)
    {
        Number = number;
        Owner = owner;
        Balance = balance;
        DailyTransferLimit = dailyTransferLimit;
        Status = status;
        OpenedAt = openedAt;
    }

    public WalletNumber Number { get; }

    public WalletOwner Owner { get; }

    public Money Balance { get; private set; }

    public Money DailyTransferLimit { get; }

    public WalletStatus Status { get; private set; }

    public DateTimeOffset OpenedAt { get; }

    public bool IsFrozen => Status == WalletStatus.Frozen;

    public WalletIdentity Identity => new(Id, Number, Owner);

    public static Wallet Open(User owner, Currency currency, DateTimeOffset now) => new(
        Guid.CreateVersion7(now),
        WalletNumber.Generate(),
        new WalletOwner(owner.Id, owner.FullName),
        Money.Zero(currency),
        Money.Of(DefaultDailyTransferLimit, currency),
        WalletStatus.Active,
        now);

    /// <summary>Rebuilds a stored wallet.</summary>
    public static Wallet Restore(
        Guid id,
        WalletNumber number,
        WalletOwner owner,
        Money balance,
        Money dailyTransferLimit,
        WalletStatus status,
        DateTimeOffset openedAt) =>
        new(id, number, owner, balance, dailyTransferLimit, status, openedAt);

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
        Raise(new WalletUnfrozen(Guid.CreateVersion7(now), now, Identity, Currency));
        return Result.Success();
    }

    internal override Result CanPost(Money change) =>
        Balance + change < Money.Zero(Currency) ? WalletErrors.InsufficientFunds : Result.Success();

    internal override Money? Post(Money change) => Balance += change;
}
