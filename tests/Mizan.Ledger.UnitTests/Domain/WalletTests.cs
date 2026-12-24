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
        var wallet = Wallet.Open(Actor, Currency.Eur, Now);

        wallet.Balance.ShouldBe(Money.Zero(Currency.Eur));
        wallet.IsFrozen.ShouldBeFalse();
        wallet.OwnerId.ShouldBe(Actor);
    }

    [Fact]
    public void Freezing_and_unfreezing_are_not_silently_repeatable()
    {
        var wallet = WalletWith(0);

        wallet.Unfreeze().Error.ShouldBe(WalletErrors.NotFrozen);
        wallet.Freeze().IsSuccess.ShouldBeTrue();
        wallet.Freeze().Error.ShouldBe(WalletErrors.AlreadyFrozen);
        wallet.Unfreeze().IsSuccess.ShouldBeTrue();
        wallet.IsFrozen.ShouldBeFalse();
    }

    [Fact]
    public void Email_addresses_ignore_case_and_surrounding_spaces() =>
        new EmailAddress("  Ayse@Example.COM ").ShouldBe(new EmailAddress("ayse@example.com"));
}
