using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.Domain.Wallets;
using static Mizan.Ledger.UnitTests.Domain.TestData;

namespace Mizan.Ledger.UnitTests.Domain;

public sealed class WalletTests
{
    [Fact]
    public void A_new_wallet_is_active_and_empty()
    {
        var customer = User.Register(new EmailAddress("ayse@example.com"), "Ayşe Yılmaz", "hash", UserRole.Customer, Now);

        var wallet = Wallet.Open(customer, Currency.Eur, Now);

        wallet.Balance.ShouldBe(Money.Zero(Currency.Eur));
        wallet.IsFrozen.ShouldBeFalse();
        wallet.Owner.ShouldBe(new WalletOwner(customer.Id, "Ayşe Yılmaz"));
    }

    [Fact]
    public void Freezing_and_unfreezing_are_not_silently_repeatable()
    {
        var wallet = WalletWith(0);

        wallet.Unfreeze(Now).Error.ShouldBe(WalletErrors.NotFrozen);
        wallet.Freeze(Now).IsSuccess.ShouldBeTrue();
        wallet.Freeze(Now).Error.ShouldBe(WalletErrors.AlreadyFrozen);
        wallet.Unfreeze(Now).IsSuccess.ShouldBeTrue();
        wallet.IsFrozen.ShouldBeFalse();
        wallet.DequeueDomainEvents().Select(raised => raised.GetType())
            .ShouldBe([typeof(WalletFrozen), typeof(WalletUnfrozen)]);
    }

    [Fact]
    public void The_risk_service_can_freeze_a_wallet_and_undo_that()
    {
        var wallet = WalletWith(0);
        var suspicion = Guid.NewGuid();

        wallet.Follow(new RiskRequest(suspicion, IsToFreeze: true, Now), Now);
        (wallet.IsFrozen, wallet.FrozenForCase).ShouldBe((true, suspicion));

        wallet.Follow(new RiskRequest(suspicion, IsToFreeze: false, Now.AddHours(1)), Now.AddHours(1));
        (wallet.IsFrozen, wallet.FrozenForCase).ShouldBe((false, null));

        wallet.DequeueDomainEvents().Select(raised => raised.GetType())
            .ShouldBe([typeof(WalletFrozen), typeof(WalletUnfrozen)]);
    }

    [Fact]
    public void What_an_operator_or_another_case_has_frozen_stays_frozen()
    {
        var frozenByOperator = WalletWith(0, status: WalletStatus.Frozen);
        frozenByOperator.Follow(new RiskRequest(Guid.NewGuid(), IsToFreeze: true, Now), Now);

        var frozenForCase = WalletWith(0);
        frozenForCase.Follow(new RiskRequest(Guid.NewGuid(), IsToFreeze: true, Now), Now);

        foreach (var wallet in new[] { frozenByOperator, frozenForCase })
        {
            wallet.Follow(new RiskRequest(Guid.NewGuid(), IsToFreeze: false, Now.AddHours(1)), Now);
            wallet.IsFrozen.ShouldBeTrue();
        }
    }

    /// <summary>Otherwise a request that was held up somewhere would freeze a wallet for good, long after it was cleared.</summary>
    [Fact]
    public void A_request_that_was_overtaken_comes_too_late()
    {
        var wallet = WalletWith(0);
        var suspicion = Guid.NewGuid();

        wallet.Follow(new RiskRequest(suspicion, IsToFreeze: false, Now.AddMinutes(5)), Now.AddMinutes(6));
        wallet.Follow(new RiskRequest(suspicion, IsToFreeze: true, Now), Now.AddMinutes(7));

        wallet.IsFrozen.ShouldBeFalse();
        wallet.DequeueDomainEvents().ShouldBeEmpty();
    }

    [Fact]
    public void An_operator_has_the_last_word_about_what_the_risk_service_has_frozen()
    {
        var wallet = WalletWith(0);
        var suspicion = Guid.NewGuid();
        wallet.Follow(new RiskRequest(suspicion, IsToFreeze: true, Now), Now);

        wallet.Unfreeze(Now).IsSuccess.ShouldBeTrue();
        wallet.Freeze(Now).IsSuccess.ShouldBeTrue();
        wallet.Follow(new RiskRequest(suspicion, IsToFreeze: false, Now.AddHours(1)), Now.AddHours(1));

        (wallet.IsFrozen, wallet.FrozenForCase).ShouldBe((true, null));
    }

    [Fact]
    public void Email_addresses_ignore_case_and_surrounding_spaces() =>
        new EmailAddress("  Ayse@Example.COM ").ShouldBe(new EmailAddress("ayse@example.com"));
}
