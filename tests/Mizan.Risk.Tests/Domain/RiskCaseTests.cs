using Mizan.Risk.Domain.Cases;
using Mizan.Risk.Domain.Rules;

namespace Mizan.Risk.Tests.Domain;

public sealed class RiskCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 30, 0, TimeSpan.Zero);
    private static readonly Guid Wallet = Guid.NewGuid();
    private static readonly Guid Operator = Guid.NewGuid();
    private static readonly Finding Urgent = new(Pattern.PassThrough, IsUrgent: true, 15_000, 14_900, Count: null);
    private static readonly Finding NotUrgent = new(Pattern.ManySenders, IsUrgent: false, 12_000, Sent: null, Count: 12);

    [Fact]
    public void Only_an_urgent_case_blocks_the_wallet_before_anybody_has_looked_at_it()
    {
        EventsOf(RiskCase.Open(Wallet, Urgent, Now)).ShouldBe([typeof(WalletBlocked)]);
        EventsOf(RiskCase.Open(Wallet, NotUrgent, Now)).ShouldBeEmpty();
    }

    [Fact]
    public void Whoever_confirms_a_suspicion_blocks_the_wallet_whatever_has_happened_to_it_since()
    {
        foreach (var finding in new[] { Urgent, NotUrgent })
        {
            var suspicion = Opened(finding);

            suspicion.Confirm(Operator, Now.AddHours(1)).IsSuccess.ShouldBeTrue();

            EventsOf(suspicion).ShouldBe([typeof(WalletBlocked)]);
            (suspicion.Status, suspicion.DecidedBy, suspicion.DecidedAt)
                .ShouldBe((CaseStatus.Confirmed, Operator, Now.AddHours(1)));
        }
    }

    [Fact]
    public void Whoever_dismisses_a_suspicion_clears_the_wallet_if_it_was_blocked()
    {
        var blocked = Opened(Urgent);
        var free = Opened(NotUrgent);

        blocked.Dismiss(Operator, Now).IsSuccess.ShouldBeTrue();
        free.Dismiss(Operator, Now).IsSuccess.ShouldBeTrue();

        EventsOf(blocked).ShouldBe([typeof(WalletCleared)]);
        EventsOf(free).ShouldBeEmpty();
        free.Status.ShouldBe(CaseStatus.Dismissed);
    }

    [Fact]
    public void Nobody_can_decide_twice()
    {
        var suspicion = Opened(Urgent);
        suspicion.Dismiss(Operator, Now);
        EventsOf(suspicion);

        suspicion.Confirm(Operator, Now).Error.ShouldBe(CaseErrors.AlreadyDecided);
        suspicion.Dismiss(Operator, Now).Error.ShouldBe(CaseErrors.AlreadyDecided);

        suspicion.Status.ShouldBe(CaseStatus.Dismissed);
        EventsOf(suspicion).ShouldBeEmpty();
    }

    [Fact]
    public void A_case_can_become_urgent_once_and_never_the_other_way_round()
    {
        var suspicion = Opened(NotUrgent);

        suspicion.Add(NotUrgent with { Pattern = Pattern.Splitting }, Now).ShouldBeFalse();
        suspicion.Add(Urgent, Now).ShouldBeTrue();
        suspicion.Add(NotUrgent, Now).ShouldBeFalse();

        suspicion.Finding.ShouldBe(Urgent);
        EventsOf(suspicion).ShouldBe([typeof(WalletBlocked)]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_figures_of_a_case_are_the_latest_ones(bool isUrgent)
    {
        var first = isUrgent ? Urgent : NotUrgent;
        var latest = first with { Received = 20_000 };
        var suspicion = Opened(first);

        suspicion.Add(first, Now).ShouldBeFalse();
        suspicion.Add(latest, Now).ShouldBeTrue();

        suspicion.Finding.ShouldBe(latest);
        EventsOf(suspicion).ShouldBeEmpty();
    }

    /// <summary>A case that was opened earlier, so that what happened then is no news any more.</summary>
    private static RiskCase Opened(Finding finding)
    {
        var suspicion = RiskCase.Open(Wallet, finding, Now);
        suspicion.DequeueDomainEvents();
        return suspicion;
    }

    private static IEnumerable<Type> EventsOf(RiskCase suspicion) =>
        suspicion.DequeueDomainEvents().Select(raised => raised.GetType());
}
