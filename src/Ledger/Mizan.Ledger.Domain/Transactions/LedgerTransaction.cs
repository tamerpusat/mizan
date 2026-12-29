using Mizan.Ledger.Domain.Bank;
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
        Guid? followUpOf,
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
        FollowUpOf = followUpOf;
        PostedAt = postedAt;
        Entries = entries;
    }

    public TransactionType Type { get; }

    public Money Amount { get; }

    public string? Description { get; }

    public Guid InitiatedBy { get; }

    /// <summary>
    /// The transaction that this one undoes or completes. Whatever the application does, the database accepts only one.
    /// </summary>
    public Guid? FollowUpOf { get; }

    public DateTimeOffset PostedAt { get; }

    public IReadOnlyList<LedgerEntry> Entries { get; }

    /// <summary>Rebuilds a stored transaction. Raises no events and touches no balances.</summary>
    public static LedgerTransaction Restore(
        Guid id,
        TransactionType type,
        Money amount,
        string? description,
        Guid initiatedBy,
        Guid? followUpOf,
        DateTimeOffset postedAt,
        IReadOnlyList<LedgerEntry> entries) =>
        new(id, type, amount, description, initiatedBy, followUpOf, postedAt, entries);

    /// <summary>
    /// Money has arrived at the bank that belongs into this wallet. It is there, so nothing can be refused any more, not
    /// even if the wallet has been frozen in the meantime.
    /// </summary>
    /// <param name="id">Chosen by whoever has seen the money arrive. So it cannot be booked twice.</param>
    /// <param name="settlement">The bank.</param>
    /// <param name="wallet">Where the money belongs.</param>
    /// <param name="amount">How much has arrived.</param>
    /// <param name="now">When it is booked.</param>
    public static LedgerTransaction Deposit(
        Guid id, SettlementAccount settlement, Wallet wallet, Money amount, DateTimeOffset now)
    {
        var posted = Post(
            TransactionType.Deposit,
            amount,
            [new Leg(settlement, -amount), new Leg(wallet, amount)],
            description: null,
            wallet.Owner.Id,
            followUpOf: null,
            now,
            id).Value;

        posted.Raise(new MoneyDeposited(Guid.CreateVersion7(now), now, posted.Id, amount, wallet.Identity));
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
            followUpOf: null,
            now);

        if (posted.IsSuccess)
        {
            posted.Value.Raise(new MoneyTransferred(
                Guid.CreateVersion7(now), now, posted.Value.Id, amount, source.Identity, destination.Identity));
        }

        return posted;
    }

    /// <summary>Takes money out of a wallet. Until the bank has paid it out, it is on its way.</summary>
    /// <param name="sentInLast24Hours">What has already left the wallet, to enforce its daily limit.</param>
    public static Result<LedgerTransaction> Withdraw(
        Wallet wallet,
        InTransitAccount inTransit,
        Iban iban,
        Money amount,
        Money sentInLast24Hours,
        Guid initiatedBy,
        DateTimeOffset now)
    {
        if (wallet.IsFrozen)
        {
            return WalletErrors.Frozen;
        }

        if (sentInLast24Hours + amount > wallet.DailyTransferLimit)
        {
            return LedgerErrors.DailyLimitExceeded(wallet.DailyTransferLimit);
        }

        var posted = Post(
            TransactionType.Withdrawal,
            amount,
            [new Leg(wallet, -amount), new Leg(inTransit, amount)],
            iban.Masked,
            initiatedBy,
            followUpOf: null,
            now);

        if (posted.IsSuccess)
        {
            posted.Value.Raise(new WithdrawalRequested(
                Guid.CreateVersion7(now), now, posted.Value.Id, amount, wallet.Identity, iban));
        }

        return posted;
    }

    /// <summary>The bank has paid out what was withdrawn.</summary>
    /// <param name="withdrawal">The withdrawal.</param>
    /// <param name="wallet">The wallet that the money came from. Nothing changes in it any more.</param>
    /// <param name="accounts">The accounts between which the money moves.</param>
    /// <param name="now">When the bank said so.</param>
    public static LedgerTransaction PayOut(
        LedgerTransaction withdrawal, Wallet wallet, HouseAccounts accounts, DateTimeOffset now)
    {
        var posted = Finish(
            withdrawal,
            TransactionType.Payout,
            [new Leg(accounts.InTransit, -withdrawal.Amount), new Leg(accounts.Settlement, withdrawal.Amount)],
            now);

        posted.Raise(new WithdrawalCompleted(
            Guid.CreateVersion7(now), now, withdrawal.Id, withdrawal.Amount, wallet.Identity));
        return posted;
    }

    /// <summary>
    /// The bank could not pay the money out, so it goes back to the wallet. Also to a frozen one: it belongs to nobody
    /// else.
    /// </summary>
    /// <param name="withdrawal">The withdrawal.</param>
    /// <param name="wallet">The wallet that the money came from.</param>
    /// <param name="accounts">The accounts of the house.</param>
    /// <param name="reason">What the bank says.</param>
    /// <param name="now">When it said so.</param>
    public static LedgerTransaction Return(
        LedgerTransaction withdrawal, Wallet wallet, HouseAccounts accounts, string reason, DateTimeOffset now)
    {
        var posted = Finish(
            withdrawal,
            TransactionType.Return,
            [new Leg(accounts.InTransit, -withdrawal.Amount), new Leg(wallet, withdrawal.Amount)],
            now);

        posted.Raise(new WithdrawalReturned(
            Guid.CreateVersion7(now), now, withdrawal.Id, withdrawal.Amount, wallet.Identity, reason));
        return posted;
    }

    /// <summary>
    /// Undoes a transfer by posting its mirror image. Frozen wallets take part on purpose: freezing a wallet and then
    /// returning the money is how fraud is handled.
    /// </summary>
    /// <param name="original">The transfer.</param>
    /// <param name="wallets">Both wallets that it has touched.</param>
    /// <param name="reason">Why it has to be undone.</param>
    /// <param name="initiatedBy">Who says so.</param>
    /// <param name="now">When that is.</param>
    public static Result<LedgerTransaction> Reverse(
        LedgerTransaction original,
        IReadOnlyCollection<Wallet> wallets,
        string reason,
        Guid initiatedBy,
        DateTimeOffset now)
    {
        // Everything else has to do with a bank, or undoes something itself. To book it back here would not bring any money
        // back from there.
        if (original.Type != TransactionType.Transfer)
        {
            return LedgerErrors.NotReversible;
        }

        var recipient = FindWallet(entry => entry.Amount.Amount > 0);
        var sender = FindWallet(entry => entry.Amount.Amount < 0);
        var posted = Post(
            TransactionType.Reversal,
            original.Amount,
            [new Leg(recipient, -original.Amount), new Leg(sender, original.Amount)],
            reason,
            initiatedBy,
            original.Id,
            now);

        if (posted.IsSuccess)
        {
            posted.Value.Raise(new TransactionReversed(
                Guid.CreateVersion7(now),
                now,
                posted.Value.Id,
                original.Id,
                original.Amount,
                From: recipient.Identity,
                To: sender.Identity));
        }

        return posted;

        Wallet FindWallet(Func<LedgerEntry, bool> isMeant) =>
            wallets.Single(wallet => wallet.Id == original.Entries.Single(isMeant).AccountId);
    }

    /// <summary>
    /// Undoes a deposit, because the bank does not have the money. Only a statement of the bank can prove that. Whatever else
    /// has come from there still is there, and would stay there if the ledger said something else.
    /// </summary>
    /// <param name="deposit">What was booked.</param>
    /// <param name="difference">What the bank says about it, if that is something else.</param>
    /// <param name="settlement">The bank.</param>
    /// <param name="wallet">Which wallet has got the money.</param>
    /// <param name="reason">Why the bank does not have it.</param>
    /// <param name="initiatedBy">Who says so.</param>
    /// <param name="now">When that is.</param>
    public static Result<LedgerTransaction> TakeBack(
        LedgerTransaction deposit,
        BankDifference? difference,
        SettlementAccount settlement,
        Wallet wallet,
        string reason,
        Guid initiatedBy,
        DateTimeOffset now)
    {
        if (deposit.Type != TransactionType.Deposit)
        {
            return LedgerErrors.NotReversible;
        }

        if (difference is not { IsMissingAtBank: true } || difference.Reference != deposit.Id)
        {
            return BankErrors.NotMissing;
        }

        var posted = Post(
            TransactionType.Reversal,
            deposit.Amount,
            [new Leg(wallet, -deposit.Amount), new Leg(settlement, deposit.Amount)],
            reason,
            initiatedBy,
            deposit.Id,
            now);

        if (posted.IsSuccess)
        {
            posted.Value.Raise(new DepositTakenBack(
                Guid.CreateVersion7(now), now, posted.Value.Id, deposit.Amount, wallet.Identity));
        }

        return posted;
    }

    /// <summary>Nothing can be refused any more: the money has already left the wallet.</summary>
    private static LedgerTransaction Finish(
        LedgerTransaction withdrawal, TransactionType type, IReadOnlyList<Leg> legs, DateTimeOffset now) =>
        withdrawal.Type == TransactionType.Withdrawal
            ? Post(type, withdrawal.Amount, legs, withdrawal.Description, withdrawal.InitiatedBy, withdrawal.Id, now).Value
            : throw new InvalidOperationException($"{withdrawal.Id} is no withdrawal, but a {withdrawal.Type}.");

    /// <summary>Checks every leg before applying any, so a refused posting leaves no trace.</summary>
    private static Result<LedgerTransaction> Post(
        TransactionType type,
        Money amount,
        IReadOnlyList<Leg> legs,
        string? description,
        Guid initiatedBy,
        Guid? followUpOf,
        DateTimeOffset now,
        Guid? id = null)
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
            id ?? Guid.CreateVersion7(now), type, amount, description, initiatedBy, followUpOf, now, entries);
    }

    private readonly record struct Leg(LedgerAccount Account, Money Change);
}
