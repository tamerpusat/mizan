using Mizan.Banking.Domain.Payouts;

namespace Mizan.Banking.Tests.Domain;

public sealed class PayoutTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 30, 0, TimeSpan.Zero);
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

    private readonly Payout _payout = Payout.Request(
        new TransferOrder(Guid.NewGuid(), 60, "TRY", "TR330006100519786457841326", "Ayşe Yılmaz"), Now);

    [Fact]
    public void The_bank_is_asked_at_once()
    {
        _payout.Status.ShouldBe(PayoutStatus.Waiting);
        _payout.NextStepAt.ShouldBe(Now);
    }

    [Fact]
    public void Once_the_bank_has_the_order_it_gets_time_to_report_on_its_own()
    {
        Learn(PayoutStatus.Accepted);

        _payout.Status.ShouldBe(PayoutStatus.Accepted);
        _payout.NextStepAt.ShouldBe(Now + Patience);
        _payout.DequeueDomainEvents().ShouldBeEmpty();
    }

    [Fact]
    public void When_the_bank_has_paid_there_is_nothing_left_to_ask()
    {
        Learn(PayoutStatus.Completed);

        (_payout.Status, _payout.FinishedAt, _payout.NextStepAt).ShouldBe((PayoutStatus.Completed, Now, null));
        _payout.DequeueDomainEvents().ShouldHaveSingleItem().ShouldBeOfType<PayoutCompleted>().PayoutId.ShouldBe(_payout.Id);
    }

    [Fact]
    public void When_the_bank_refuses_the_reason_is_passed_on()
    {
        Learn(PayoutStatus.Rejected, RejectionReason.AccountClosed);

        (_payout.Status, _payout.FinishedAt, _payout.NextStepAt).ShouldBe((PayoutStatus.Rejected, Now, null));
        _payout.DequeueDomainEvents().ShouldHaveSingleItem().ShouldBeOfType<PayoutRejected>()
            .Reason.ShouldBe(RejectionReason.AccountClosed);
    }

    /// <summary>It is asked for the outcome, and it reports it as well. Both can arrive, in any order.</summary>
    [Fact]
    public void What_the_bank_has_already_said_changes_nothing()
    {
        Learn(PayoutStatus.Completed);
        _payout.DequeueDomainEvents();

        Learn(PayoutStatus.Completed);
        Learn(PayoutStatus.Accepted);
        _payout.WaitLonger(Now);

        (_payout.Status, _payout.NextStepAt).ShouldBe((PayoutStatus.Completed, null));
        _payout.DequeueDomainEvents().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(PayoutStatus.Completed, PayoutStatus.Rejected)]
    [InlineData(PayoutStatus.Rejected, PayoutStatus.Completed)]
    internal void If_the_bank_contradicts_itself_a_person_has_to_ask_why(PayoutStatus first, PayoutStatus second)
    {
        Learn(first);

        Should.Throw<InvalidOperationException>(() => Learn(second));

        _payout.Status.ShouldBe(first);
    }

    [Fact]
    public void A_bank_that_does_not_answer_is_asked_less_and_less_often_but_never_given_up()
    {
        var pauses = Enumerable.Range(0, 1_000).Select(_ =>
        {
            _payout.WaitLonger(Now);
            return (_payout.NextStepAt!.Value - Now).TotalSeconds;
        }).ToList();

        pauses.Take(10).ShouldBe([2, 4, 8, 16, 32, 64, 128, 256, 300, 300]);
        pauses[^1].ShouldBe(300);
        _payout.Status.ShouldBe(PayoutStatus.Waiting);
    }

    [Fact]
    public void After_an_answer_the_patience_starts_anew()
    {
        _payout.WaitLonger(Now);
        _payout.WaitLonger(Now);
        Learn(PayoutStatus.Accepted);

        _payout.WaitLonger(Now);

        _payout.NextStepAt.ShouldBe(Now.AddSeconds(2));
    }

    [Theory]
    [InlineData("AC01", RejectionReason.AccountUnknown)]
    [InlineData("AC04", RejectionReason.AccountClosed)]
    [InlineData("AC06", RejectionReason.AccountBlocked)]
    [InlineData("BE01", RejectionReason.NotTheOwner)]
    [InlineData("AM05", RejectionReason.Other)]
    [InlineData(null, RejectionReason.Other)]
    internal void The_codes_of_the_banks_are_put_into_words(string? code, RejectionReason meaning) =>
        ReasonCode.Meaning(code).ShouldBe(meaning);

    private void Learn(PayoutStatus status, RejectionReason? reason = null) =>
        _payout.Learn(new BankAnswer(status, reason), Now, Patience);
}
