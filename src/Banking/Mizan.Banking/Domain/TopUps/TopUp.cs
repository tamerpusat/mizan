using Mizan.Banking.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Banking.Domain.TopUps;

/// <summary>
/// Money that a customer adds to a wallet by paying it at the bank. The bank knows the payment by the same id, and so does
/// the ledger when it books the money.
/// </summary>
internal sealed class TopUp : AggregateRoot
{
    /// <summary>For how long the customer can pay. The bank does not take any money after that.</summary>
    public static readonly TimeSpan TimeToPay = TimeSpan.FromMinutes(30);

    /// <summary>Somebody can pay in the last second, and the bank needs a moment, too.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

    private TopUp(
        Guid id,
        Guid walletId,
        Guid ownerId,
        Money amount,
        DateTimeOffset startedAt,
        TopUpStatus status,
        DateTimeOffset? nextStepAt,
        DateTimeOffset? finishedAt)
        : base(id)
    {
        WalletId = walletId;
        OwnerId = ownerId;
        Amount = amount;
        StartedAt = startedAt;
        Status = status;
        NextStepAt = nextStepAt;
        FinishedAt = finishedAt;
    }

    public Guid WalletId { get; }

    public Guid OwnerId { get; }

    public Money Amount { get; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset PayUntil => StartedAt + TimeToPay;

    public TopUpStatus Status { get; private set; }

    /// <summary>When the bank has to be asked. Null if there is nothing left to ask.</summary>
    public DateTimeOffset? NextStepAt { get; private set; }

    public DateTimeOffset? FinishedAt { get; private set; }

    /// <param name="wallet">Where the money belongs.</param>
    /// <param name="amount">How much the customer wants to pay.</param>
    /// <param name="now">When they have said so.</param>
    /// <param name="patience">How long to wait for the bank to report on its own.</param>
    public static Result<TopUp> Start(KnownWallet wallet, decimal amount, DateTimeOffset now, TimeSpan patience)
    {
        if (wallet.IsFrozen)
        {
            return TopUpErrors.WalletFrozen;
        }

        var money = Money.CreatePositive(amount, wallet.Currency);
        return money.IsFailure
            ? money.Error
            : new TopUp(
                Guid.CreateVersion7(now),
                wallet.Id,
                wallet.OwnerId,
                money.Value,
                now,
                TopUpStatus.Started,
                nextStepAt: now + patience,
                finishedAt: null);
    }

    /// <summary>Rebuilds a stored one.</summary>
    public static TopUp Restore(
        Guid id,
        Guid walletId,
        Guid ownerId,
        Money amount,
        DateTimeOffset startedAt,
        TopUpStatus status,
        DateTimeOffset? nextStepAt,
        DateTimeOffset? finishedAt) =>
        new(id, walletId, ownerId, amount, startedAt, status, nextStepAt, finishedAt);

    /// <summary>
    /// The bank has said something, either because it was asked or on its own. It can say the same thing twice, and an
    /// older answer can arrive after a newer one.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The bank takes back that the customer has paid. The money is in the wallet already, so a person has to find out what
    /// has happened.
    /// </exception>
    public void Learn(PaymentState state, DateTimeOffset now, TimeSpan patience)
    {
        switch (state)
        {
            // Also if nobody expects it any more: the money is there, so it has to be booked.
            case PaymentState.Paid when Status != TopUpStatus.Paid:
                Finish(TopUpStatus.Paid, now);
                Raise(new TopUpPaid(Guid.CreateVersion7(now), now, Id, WalletId, Amount));
                break;

            case PaymentState.Failed when Status == TopUpStatus.Paid:
                throw new InvalidOperationException($"The bank says that {Id} has failed, after it has said that it is paid.");

            case PaymentState.Failed when Status == TopUpStatus.Started:
            case PaymentState.Open when Status == TopUpStatus.Started && now >= PayUntil + Grace:
                Finish(TopUpStatus.NotPaid, now);
                break;

            case PaymentState.Open:
                WaitLonger(now, patience);
                break;
        }
    }

    /// <summary>
    /// Nothing new. The bank is asked again when as much time has passed as until now: the longer it takes, the less likely
    /// it is that the customer still pays.
    /// </summary>
    public void WaitLonger(DateTimeOffset now, TimeSpan patience)
    {
        if (Status != TopUpStatus.Started)
        {
            return;
        }

        var age = now - StartedAt;
        var next = now + (age > patience ? age : patience);
        var end = PayUntil + Grace;
        NextStepAt = now < end && next > end ? end : next;
    }

    private void Finish(TopUpStatus status, DateTimeOffset now)
    {
        Status = status;
        FinishedAt = now;
        NextStepAt = null;
    }
}
