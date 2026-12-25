using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Domain.Wallets;

namespace Mizan.Banking.Tests.Domain;

public sealed class TopUpTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 30, 0, TimeSpan.Zero);
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);
    private static readonly KnownWallet Wallet = new(Guid.NewGuid(), Guid.NewGuid(), Currency.Try, IsFrozen: false);

    private readonly TopUp _topUp = TopUp.Start(Wallet, 250.75m, Now, Patience).Value;

    [Fact]
    public void The_customer_has_half_an_hour_to_pay()
    {
        (_topUp.Status, _topUp.PayUntil).ShouldBe((TopUpStatus.Started, Now.AddMinutes(30)));
        (_topUp.WalletId, _topUp.OwnerId, _topUp.Amount).ShouldBe((Wallet.Id, Wallet.OwnerId, Money.Of(250.75m, Currency.Try)));
    }

    [Fact]
    public void Nobody_is_sent_to_the_bank_in_vain()
    {
        TopUp.Start(Wallet with { IsFrozen = true }, 10, Now, Patience).Error.ShouldBe(TopUpErrors.WalletFrozen);
        TopUp.Start(Wallet, 0, Now, Patience).Error.ShouldBe(MoneyErrors.NotPositive);
        TopUp.Start(Wallet, 0.001m, Now, Patience).Error.ShouldBe(MoneyErrors.TooManyDecimals);
    }

    [Fact]
    public void When_the_money_has_arrived_the_ledger_has_to_know()
    {
        _topUp.Learn(PaymentState.Paid, Now, Patience);

        (_topUp.Status, _topUp.FinishedAt, _topUp.NextStepAt).ShouldBe((TopUpStatus.Paid, Now, null));
        var paid = _topUp.DequeueDomainEvents().ShouldHaveSingleItem().ShouldBeOfType<TopUpPaid>();
        (paid.TopUpId, paid.WalletId, paid.Amount).ShouldBe((_topUp.Id, Wallet.Id, _topUp.Amount));
    }

    [Fact]
    public void When_the_customer_has_changed_their_mind_nothing_happens()
    {
        _topUp.Learn(PaymentState.Failed, Now, Patience);

        (_topUp.Status, _topUp.FinishedAt, _topUp.NextStepAt).ShouldBe((TopUpStatus.NotPaid, Now, null));
        _topUp.DequeueDomainEvents().ShouldBeEmpty();
    }

    /// <summary>The bank is asked, and reports on its own as well. Both can arrive, in any order.</summary>
    [Fact]
    public void What_the_bank_has_already_said_changes_nothing()
    {
        _topUp.Learn(PaymentState.Paid, Now, Patience);
        _topUp.DequeueDomainEvents();

        _topUp.Learn(PaymentState.Paid, Now, Patience);
        _topUp.Learn(PaymentState.Open, Now, Patience);
        _topUp.WaitLonger(Now, Patience);

        (_topUp.Status, _topUp.NextStepAt).ShouldBe((TopUpStatus.Paid, null));
        _topUp.DequeueDomainEvents().ShouldBeEmpty();
    }

    /// <summary>Whatever anybody has thought before: it is there, so it belongs to somebody.</summary>
    [Fact]
    public void Money_that_nobody_expected_any_more_is_booked_too()
    {
        _topUp.Learn(PaymentState.Failed, Now, Patience);

        _topUp.Learn(PaymentState.Paid, Now, Patience);

        _topUp.Status.ShouldBe(TopUpStatus.Paid);
        _topUp.DequeueDomainEvents().Count.ShouldBe(1);
    }

    [Fact]
    public void If_the_bank_takes_back_that_it_has_the_money_a_person_has_to_ask_why()
    {
        _topUp.Learn(PaymentState.Paid, Now, Patience);

        Should.Throw<InvalidOperationException>(() => _topUp.Learn(PaymentState.Failed, Now, Patience));

        _topUp.Status.ShouldBe(TopUpStatus.Paid);
    }

    /// <summary>Whoever has not paid after ten minutes will probably not do so in the eleventh.</summary>
    [Fact]
    public void The_bank_is_asked_less_and_less_often_until_nobody_can_pay_any_more()
    {
        var questions = new List<double>();
        while (_topUp.NextStepAt is { } time)
        {
            questions.Add((time - Now).TotalMinutes);
            _topUp.Learn(PaymentState.Open, time, Patience);
        }

        questions.ShouldBe([1, 2, 4, 8, 16, 32, 35]);
        _topUp.Status.ShouldBe(TopUpStatus.NotPaid);
    }

    /// <summary>The customer may have paid, and only the bank can say so.</summary>
    [Fact]
    public void As_long_as_the_bank_says_nothing_it_is_asked_again()
    {
        foreach (var _ in Enumerable.Range(0, 20))
        {
            _topUp.WaitLonger(_topUp.NextStepAt!.Value, Patience);
        }

        _topUp.Status.ShouldBe(TopUpStatus.Started);
        _topUp.NextStepAt.ShouldNotBeNull().ShouldBeGreaterThan(Now.AddDays(1));
    }
}
