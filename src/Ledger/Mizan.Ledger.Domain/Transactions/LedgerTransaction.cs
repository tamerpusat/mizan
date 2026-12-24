using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>
/// A balanced set of ledger entries. Once posted it never changes; a mistake is corrected by posting
/// the opposite entries as a new transaction.
/// </summary>
public sealed class LedgerTransaction : AggregateRoot
{
    private LedgerTransaction(
        Guid id,
        TransactionType type,
        Money amount,
        string? description,
        Guid initiatedBy,
        Guid? reversalOf,
        DateTimeOffset postedAt,
        IReadOnlyList<LedgerEntry> entries)
        : base(id)
    {
        if (entries.Count < 2 || entries.Sum(entry => entry.Amount.Amount) != 0)
        {
            throw new InvalidOperationException($"Transaction {id} does not balance.");
        }

        Type = type;
        Amount = amount;
        Description = description;
        InitiatedBy = initiatedBy;
        ReversalOf = reversalOf;
        PostedAt = postedAt;
        Entries = entries;
    }

    public TransactionType Type { get; }

    public Money Amount { get; }

    public string? Description { get; }

    public Guid InitiatedBy { get; }

    public Guid? ReversalOf { get; }

    public DateTimeOffset PostedAt { get; }

    public IReadOnlyList<LedgerEntry> Entries { get; }

    /// <summary>Rebuilds a stored transaction. Raises no events and touches no balances.</summary>
    public static LedgerTransaction Restore(
        Guid id,
        TransactionType type,
        Money amount,
        string? description,
        Guid initiatedBy,
        Guid? reversalOf,
        DateTimeOffset postedAt,
        IReadOnlyList<LedgerEntry> entries) =>
        new(id, type, amount, description, initiatedBy, reversalOf, postedAt, entries);

    public static Result<LedgerTransaction> Deposit(
        SettlementAccount settlement,
        Wallet wallet,
        Money amount,
        Guid initiatedBy,
        DateTimeOffset now)
    {
        if (wallet.IsFrozen)
        {
            return WalletErrors.Frozen;
        }

        var posted = Post(
            TransactionType.Deposit,
            amount,
            [new Leg(settlement, -amount), new Leg(wallet, amount)],
            description: null,
            initiatedBy,
            reversalOf: null,
            now);

        if (posted.IsSuccess)
        {
            posted.Value.Raise(new MoneyDeposited(
                Guid.CreateVersion7(now), now, posted.Value.Id, amount, wallet.Identity));
        }

        return posted;
    }

    /// <param name="sentInLast24Hours">What the source wallet has already sent, to enforce its daily limit.</param>
    public static Result<LedgerTransaction> Transfer(
        Wallet source,
        Wallet destination,
        Money amount,
        Money sentInLast24Hours,
        string? description,
        Guid initiatedBy,
        DateTimeOffset now)
    {
        if (source.Id == destination.Id)
        {
            return LedgerErrors.SameWallet;
        }

        if (source.IsFrozen)
        {
            return WalletErrors.Frozen;
        }

        if (destination.IsFrozen)
        {
            return LedgerErrors.RecipientCannotReceive;
        }

        // Checked before the limit, which can only be compared with an amount in the wallet's own currency.
        if (source.Currency != destination.Currency || source.Currency != amount.Currency)
        {
            return LedgerErrors.CurrencyMismatch;
        }

        if (sentInLast24Hours + amount > source.DailyTransferLimit)
        {
            return LedgerErrors.DailyLimitExceeded(source.DailyTransferLimit);
        }

        var posted = Post(
            TransactionType.Transfer,
            amount,
            [new Leg(source, -amount), new Leg(destination, amount)],
            description,
            initiatedBy,
            reversalOf: null,
            now);

        if (posted.IsSuccess)
        {
            posted.Value.Raise(new MoneyTransferred(
                Guid.CreateVersion7(now), now, posted.Value.Id, amount, source.Identity, destination.Identity));
        }

        return posted;
    }

    /// <summary>
    /// Undoes a transaction by posting its mirror image. Frozen wallets take part on purpose: freezing
    /// a wallet and then returning the money is how fraud is handled.
    /// </summary>
    /// <param name="accounts">Every account that the original transaction touched.</param>
    public static Result<LedgerTransaction> Reverse(
        LedgerTransaction original,
        IReadOnlyCollection<LedgerAccount> accounts,
        string reason,
        Guid initiatedBy,
        DateTimeOffset now)
    {
        if (original.Type == TransactionType.Reversal)
        {
            return LedgerErrors.CannotReverseReversal;
        }

        var legs = original.Entries
            .Select(entry => new Leg(accounts.Single(account => account.Id == entry.AccountId), -entry.Amount))
            .ToList();

        var posted = Post(
            TransactionType.Reversal, original.Amount, legs, reason, initiatedBy, original.Id, now);

        if (posted.IsSuccess)
        {
            posted.Value.Raise(new TransactionReversed(
                Guid.CreateVersion7(now),
                now,
                posted.Value.Id,
                original.Id,
                original.Amount,
                From: FindWallet(change => change.Amount < 0)!.Identity,
                To: FindWallet(change => change.Amount > 0)?.Identity));
        }

        return posted;

        Wallet? FindWallet(Func<Money, bool> hasChange) => legs
            .Where(leg => hasChange(leg.Change))
            .Select(leg => leg.Account)
            .OfType<Wallet>()
            .SingleOrDefault();
    }

    /// <summary>Checks every leg before applying any, so a refused posting leaves no trace.</summary>
    private static Result<LedgerTransaction> Post(
        TransactionType type,
        Money amount,
        IReadOnlyList<Leg> legs,
        string? description,
        Guid initiatedBy,
        Guid? reversalOf,
        DateTimeOffset now)
    {
        foreach (var leg in legs)
        {
            if (leg.Account.Currency != leg.Change.Currency)
            {
                return LedgerErrors.CurrencyMismatch;
            }

            var allowed = leg.Account.CanPost(leg.Change);
            if (allowed.IsFailure)
            {
                return allowed.Error;
            }
        }

        var entries = legs
            .Select(leg => new LedgerEntry(leg.Account.Id, leg.Change, leg.Account.Post(leg.Change)))
            .ToList();

        return new LedgerTransaction(
            Guid.CreateVersion7(now), type, amount, description, initiatedBy, reversalOf, now, entries);
    }

    private readonly record struct Leg(LedgerAccount Account, Money Change);
}
