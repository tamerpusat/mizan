using Mizan.SharedKernel;

namespace Mizan.Banking.Domain.Payouts;

/// <summary>
/// Money that the bank has to pay to a customer. It has the id of the withdrawal in the ledger, and the bank knows it by
/// the same one.
/// </summary>
internal sealed class Payout : AggregateRoot
{
    private static readonly TimeSpan LongestPause = TimeSpan.FromMinutes(5);

    private Payout(
        TransferOrder order,
        DateTimeOffset requestedAt,
        PayoutStatus status,
        RejectionReason? reason,
        int unanswered,
        DateTimeOffset? nextStepAt,
        DateTimeOffset? finishedAt)
        : base(order.Reference)
    {
        Order = order;
        RequestedAt = requestedAt;
        Status = status;
        Reason = reason;
        Unanswered = unanswered;
        NextStepAt = nextStepAt;
        FinishedAt = finishedAt;
    }

    public TransferOrder Order { get; }

    public DateTimeOffset RequestedAt { get; }

    public PayoutStatus Status { get; private set; }

    /// <summary>Why the bank has rejected it.</summary>
    public RejectionReason? Reason { get; private set; }

    /// <summary>How often in a row the bank did not answer.</summary>
    public int Unanswered { get; private set; }

    /// <summary>When the bank has to be asked. Null if there is nothing left to ask.</summary>
    public DateTimeOffset? NextStepAt { get; private set; }

    public DateTimeOffset? FinishedAt { get; private set; }

    /// <param name="order">What the bank has to do.</param>
    /// <param name="requestedAt">When the customer has asked for it. They have been waiting since then.</param>
    public static Payout Request(TransferOrder order, DateTimeOffset requestedAt) => new(
        order,
        requestedAt,
        PayoutStatus.Waiting,
        reason: null,
        unanswered: 0,
        nextStepAt: requestedAt,
        finishedAt: null);

    /// <summary>Rebuilds a stored payout.</summary>
    public static Payout Restore(
        TransferOrder order,
        DateTimeOffset requestedAt,
        PayoutStatus status,
        RejectionReason? reason,
        int unanswered,
        DateTimeOffset? nextStepAt,
        DateTimeOffset? finishedAt) =>
        new(order, requestedAt, status, reason, unanswered, nextStepAt, finishedAt);

    /// <summary>
    /// The bank has said something, either because it was asked or on its own. It can say the same thing twice, and an
    /// older answer can arrive after a newer one.
    /// </summary>
    /// <param name="answer">What it has said.</param>
    /// <param name="now">When that is.</param>
    /// <param name="askAgainAfter">How long to wait for the bank to report the outcome on its own.</param>
    /// <exception cref="InvalidOperationException">
    /// The bank contradicts itself: first it has paid and now it has not, or the other way round. Only a person can find
    /// out where the money is.
    /// </exception>
    public void Learn(BankAnswer answer, DateTimeOffset now, TimeSpan askAgainAfter)
    {
        if (answer.Status == PayoutStatus.Accepted)
        {
            if (FinishedAt is null)
            {
                Status = PayoutStatus.Accepted;
                Unanswered = 0;
                NextStepAt = now + askAgainAfter;
            }

            return;
        }

        if (FinishedAt is not null)
        {
            if (answer.Status != Status)
            {
                throw new InvalidOperationException($"The bank says {answer.Status} about {Id}, after it has said {Status}.");
            }

            return;
        }

        Status = answer.Status;
        Reason = answer.Reason;
        FinishedAt = now;
        NextStepAt = null;
        Raise(Status == PayoutStatus.Completed
            ? new PayoutCompleted(Guid.CreateVersion7(now), now, Id)
            : new PayoutRejected(Guid.CreateVersion7(now), now, Id, answer.Reason ?? RejectionReason.Other));
    }

    /// <summary>
    /// The bank did not answer. It is asked again after 2, 4, 8, … seconds, and for as long as it takes: to give up would
    /// mean that the money is nowhere.
    /// </summary>
    public void WaitLonger(DateTimeOffset now)
    {
        if (FinishedAt is not null)
        {
            return;
        }

        Unanswered++;
        var pause = TimeSpan.FromSeconds(Math.Pow(2, Math.Min(Unanswered, 10)));
        NextStepAt = now + (pause < LongestPause ? pause : LongestPause);
    }
}
