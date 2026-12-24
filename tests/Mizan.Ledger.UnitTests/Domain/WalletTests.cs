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
    public void Email_addresses_ignore_case_and_surrounding_spaces() =>
        new EmailAddress("  Ayse@Example.COM ").ShouldBe(new EmailAddress("ayse@example.com"));
}
