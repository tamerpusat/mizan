using Mizan.Ledger.Domain.Transactions;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Wallets;

/// <summary>A customer's money in one currency. The balance can never go below zero.</summary>
public sealed class Wallet : LedgerAccount
{
    public const decimal DefaultDailyTransferLimit = 50_000m;

    private Wallet(
        Guid id,
        WalletNumber number,
        Guid ownerId,
        Money balance,
        Money dailyTransferLimit,
        WalletStatus status,
        DateTimeOffset openedAt)
        : base(id, balance.Currency)
    {
        Number = number;
        OwnerId = ownerId;
        Balance = balance;
        DailyTransferLimit = dailyTransferLimit;
        Status = status;
        OpenedAt = openedAt;
    }

    public WalletNumber Number { get; }

    public Guid OwnerId { get; }

    public Money Balance { get; private set; }

    public Money DailyTransferLimit { get; }

    public WalletStatus Status { get; private set; }

    public DateTimeOffset OpenedAt { get; }

    public bool IsFrozen => Status == WalletStatus.Frozen;

    public static Wallet Open(Guid ownerId, Currency currency, DateTimeOffset now) => new(
        Guid.CreateVersion7(now),
        WalletNumber.Generate(),
        ownerId,
        Money.Zero(currency),
        Money.Of(DefaultDailyTransferLimit, currency),
        WalletStatus.Active,
        now);

    /// <summary>Rebuilds a stored wallet.</summary>
    public static Wallet Restore(
        Guid id,
        WalletNumber number,
        Guid ownerId,
        Money balance,
        Money dailyTransferLimit,
        WalletStatus status,
        DateTimeOffset openedAt) =>
        new(id, number, ownerId, balance, dailyTransferLimit, status, openedAt);

    public Result Freeze()
    {
        if (IsFrozen)
        {
            return WalletErrors.AlreadyFrozen;
        }

        Status = WalletStatus.Frozen;
        return Result.Success();
    }

    public Result Unfreeze()
    {
        if (!IsFrozen)
        {
            return WalletErrors.NotFrozen;
        }

        Status = WalletStatus.Active;
        return Result.Success();
    }

    internal override Result CanPost(Money change) =>
        Balance + change < Money.Zero(Currency) ? WalletErrors.InsufficientFunds : Result.Success();

    internal override Money? Post(Money change) => Balance += change;
}
