using Mizan.Risk.Domain.Rules;
using Mizan.SharedKernel;

namespace Mizan.Risk.Domain.Cases;

/// <summary>
/// A suspicion about a wallet. A rule can raise it, but only a person can decide whether it is true. A wallet has at
/// most one open case, so nobody has to decide about it twice.
/// </summary>
internal sealed class RiskCase : AggregateRoot
{
    private RiskCase(
        Guid id,
        Guid walletId,
        Finding finding,
        DateTimeOffset openedAt,
        CaseStatus status,
        Guid? decidedBy,
        DateTimeOffset? decidedAt)
        : base(id)
    {
        WalletId = walletId;
        Finding = finding;
        OpenedAt = openedAt;
        Status = status;
        DecidedBy = decidedBy;
        DecidedAt = decidedAt;
    }

    public Guid WalletId { get; }

    /// <summary>The most serious thing that has been found so far, with the latest figures.</summary>
    public Finding Finding { get; private set; }

    public DateTimeOffset OpenedAt { get; }

    public CaseStatus Status { get; private set; }

    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public static RiskCase Open(Guid walletId, Finding finding, DateTimeOffset now)
    {
        var opened = new RiskCase(
            Guid.CreateVersion7(now), walletId, finding, now, CaseStatus.Open, decidedBy: null, decidedAt: null);
        if (finding.IsUrgent)
        {
            opened.Freeze(now);
        }

        return opened;
    }

    /// <summary>Rebuilds a stored case.</summary>
    public static RiskCase Restore(
        Guid id,
        Guid walletId,
        Finding finding,
        DateTimeOffset openedAt,
        CaseStatus status,
        Guid? decidedBy,
        DateTimeOffset? decidedAt) =>
        new(id, walletId, finding, openedAt, status, decidedBy, decidedAt);

    /// <summary>The wallet has gone on, and nobody has decided yet.</summary>
    /// <param name="finding">What the rules say now.</param>
    /// <param name="now">When that is.</param>
    /// <returns>Whether that changes anything: the case has become urgent, or its figures are different.</returns>
    public bool Add(Finding finding, DateTimeOffset now)
    {
        var becomesUrgent = finding.IsUrgent && !Finding.IsUrgent;
        var hasNewFigures = finding.Pattern == Finding.Pattern && finding != Finding;
        if (!becomesUrgent && !hasNewFigures)
        {
            return false;
        }

        Finding = finding;
        if (becomesUrgent)
        {
            Freeze(now);
        }

        return true;
    }

    /// <summary>Freezes the wallet in any case. Somebody may have allowed it again in the meantime.</summary>
    public Result Confirm(Guid decidedBy, DateTimeOffset now)
    {
        var decided = Decide(CaseStatus.Confirmed, decidedBy, now);
        if (decided.IsSuccess)
        {
            Freeze(now);
        }

        return decided;
    }

    public Result Dismiss(Guid decidedBy, DateTimeOffset now)
    {
        var decided = Decide(CaseStatus.Dismissed, decidedBy, now);
        if (decided.IsSuccess && Finding.IsUrgent)
        {
            Raise(new WalletCleared(Guid.CreateVersion7(now), now, WalletId, Id));
        }

        return decided;
    }

    private Result Decide(CaseStatus status, Guid decidedBy, DateTimeOffset now)
    {
        if (Status != CaseStatus.Open)
        {
            return CaseErrors.AlreadyDecided;
        }

        Status = status;
        DecidedBy = decidedBy;
        DecidedAt = now;
        return Result.Success();
    }

    private void Freeze(DateTimeOffset now) =>
        Raise(new WalletBlocked(Guid.CreateVersion7(now), now, WalletId, Id));
}
