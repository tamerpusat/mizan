using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using static Mizan.Ledger.UnitTests.Domain.TestData;

namespace Mizan.Ledger.UnitTests.Domain;

public sealed class LedgerTransactionTests
{
    [Fact]
    public void Transfer_moves_the_amount_and_records_both_sides()
    {
        var source = WalletWith(500);
        var destination = WalletWith(20);

        var transaction = Transfer(source, destination, 120.50m).Value;

        source.Balance.ShouldBe(Lira(379.50m));
        destination.Balance.ShouldBe(Lira(140.50m));
        transaction.Entries.ShouldBe(
        [
            new LedgerEntry(source.Id, Lira(-120.50m), Lira(379.50m)),
            new LedgerEntry(destination.Id, Lira(120.50m), Lira(140.50m)),
        ]);
    }

    [Fact]
    public void Transfer_can_empty_the_wallet_to_the_last_cent()
    {
        var source = WalletWith(100);

        Transfer(source, WalletWith(0), 100).IsSuccess.ShouldBeTrue();

        source.Balance.ShouldBe(Lira(0));
    }

    [Fact]
    public void Transfer_beyond_the_balance_is_refused_and_changes_nothing()
    {
        var source = WalletWith(100);
        var destination = WalletWith(0);

        var result = Transfer(source, destination, 100.01m);

        result.Error.ShouldBe(WalletErrors.InsufficientFunds);
        source.Balance.ShouldBe(Lira(100));
        destination.Balance.ShouldBe(Lira(0));
    }

    [Fact]
    public void Transfer_to_the_same_wallet_is_refused()
    {
        var wallet = WalletWith(100);

        Transfer(wallet, wallet, 10).Error.ShouldBe(LedgerErrors.SameWallet);
    }

    [Fact]
    public void Transfer_between_currencies_is_refused() =>
        Transfer(WalletWith(100), WalletWith(100, Currency.Usd), 10).Error.ShouldBe(LedgerErrors.CurrencyMismatch);

    [Fact]
    public void Transfer_from_a_frozen_wallet_is_refused() =>
        Transfer(WalletWith(100, status: WalletStatus.Frozen), WalletWith(0), 10).Error.ShouldBe(WalletErrors.Frozen);

    [Fact]
    public void Sender_is_not_told_that_the_recipient_is_frozen() =>
        Transfer(WalletWith(100), WalletWith(0, status: WalletStatus.Frozen), 10)
            .Error.ShouldBe(LedgerErrors.RecipientCannotReceive);

    [Theory]
    [InlineData(600, 400, true)]
    [InlineData(600, 400.01, false)]
    [InlineData(0, 1000, true)]
    [InlineData(1000, 0.01, false)]
    public void Daily_limit_counts_what_was_already_sent(decimal alreadySent, decimal amount, bool allowed)
    {
        var source = WalletWith(10_000, dailyLimit: 1_000);

        var result = Transfer(source, WalletWith(0), amount, alreadySent);

        result.IsSuccess.ShouldBe(allowed);
        if (!allowed)
        {
            result.Error.Code.ShouldBe("Transfer.DailyLimitExceeded");
        }
    }

    [Fact]
    public void Transfer_raises_one_event()
    {
        var source = WalletWith(100);
        var destination = WalletWith(0);

        var transaction = Transfer(source, destination, 40).Value;

        var raised = transaction.DequeueDomainEvents().ShouldHaveSingleItem().ShouldBeOfType<MoneyTransferred>();
        raised.TransactionId.ShouldBe(transaction.Id);
        raised.SourceWalletId.ShouldBe(source.Id);
        raised.DestinationWalletId.ShouldBe(destination.Id);
        raised.Amount.ShouldBe(40);
        transaction.DequeueDomainEvents().ShouldBeEmpty();
    }

    [Fact]
    public void Deposit_is_balanced_by_the_settlement_account()
    {
        var settlement = Settlement();
        var wallet = WalletWith(0);

        var transaction = LedgerTransaction.Deposit(settlement, wallet, Lira(250), Actor, Now).Value;

        wallet.Balance.ShouldBe(Lira(250));
        transaction.Entries.ShouldBe(
        [
            new LedgerEntry(settlement.Id, Lira(-250), BalanceAfter: null),
            new LedgerEntry(wallet.Id, Lira(250), Lira(250)),
        ]);
    }

    [Fact]
    public void Deposit_to_a_frozen_wallet_is_refused() =>
        LedgerTransaction.Deposit(Settlement(), WalletWith(0, status: WalletStatus.Frozen), Lira(10), Actor, Now)
            .Error.ShouldBe(WalletErrors.Frozen);

    [Fact]
    public void Deposit_in_another_currency_is_refused() =>
        LedgerTransaction.Deposit(Settlement(), WalletWith(0, Currency.Eur), Lira(10), Actor, Now)
            .Error.ShouldBe(LedgerErrors.CurrencyMismatch);

    [Fact]
    public void Reversal_puts_the_money_back_and_points_at_the_original()
    {
        var source = WalletWith(100);
        var destination = WalletWith(0);
        var original = Transfer(source, destination, 60).Value;

        var reversal = LedgerTransaction.Reverse(original, [source, destination], "Sent twice", Actor, Now).Value;

        source.Balance.ShouldBe(Lira(100));
        destination.Balance.ShouldBe(Lira(0));
        reversal.Type.ShouldBe(TransactionType.Reversal);
        reversal.ReversalOf.ShouldBe(original.Id);
    }

    [Fact]
    public void Reversal_works_on_frozen_wallets()
    {
        var source = WalletWith(100);
        var destination = WalletWith(0);
        var original = Transfer(source, destination, 60).Value;
        destination.Freeze();

        LedgerTransaction.Reverse(original, [source, destination], "Fraud", Actor, Now).IsSuccess.ShouldBeTrue();

        source.Balance.ShouldBe(Lira(100));
    }

    [Fact]
    public void Reversal_is_refused_when_the_money_has_already_been_spent()
    {
        var source = WalletWith(100);
        var destination = WalletWith(0);
        var original = Transfer(source, destination, 60).Value;
        Transfer(destination, WalletWith(0), 50).IsSuccess.ShouldBeTrue();

        var result = LedgerTransaction.Reverse(original, [source, destination], "Too late", Actor, Now);

        result.Error.ShouldBe(WalletErrors.InsufficientFunds);
        source.Balance.ShouldBe(Lira(40));
        destination.Balance.ShouldBe(Lira(10));
    }

    [Fact]
    public void Reversal_cannot_be_reversed()
    {
        var source = WalletWith(100);
        var destination = WalletWith(0);
        var original = Transfer(source, destination, 60).Value;
        var reversal = LedgerTransaction.Reverse(original, [source, destination], "Mistake", Actor, Now).Value;

        LedgerTransaction.Reverse(reversal, [source, destination], "Undo", Actor, Now)
            .Error.ShouldBe(LedgerErrors.CannotReverseReversal);
    }

    [Fact]
    public void A_stored_transaction_that_does_not_balance_cannot_be_loaded()
    {
        LedgerEntry[] entries =
        [
            new(Guid.NewGuid(), Lira(-10), Lira(0)),
            new(Guid.NewGuid(), Lira(9.99m), Lira(9.99m)),
        ];

        Should.Throw<InvalidOperationException>(() => LedgerTransaction.Restore(
            Guid.NewGuid(), TransactionType.Transfer, Lira(10), null, Actor, null, Now, entries));
    }

    /// <summary>
    /// The rule the whole system rests on, checked against thousands of random operations rather than
    /// hand-picked examples. The seed is part of the test name, so a failure can be replayed.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(2026)]
    public void Money_is_never_created_or_lost(int seed)
    {
        var random = new Random(seed);
        var settlement = Settlement();
        var wallets = Enumerable.Range(0, 6).Select(_ => WalletWith(0, dailyLimit: 1_000_000)).ToList();
        var ledger = new List<LedgerTransaction>();
        var refused = 0;

        for (var i = 0; i < 5_000; i++)
        {
            var wallet = wallets[random.Next(wallets.Count)];
            var other = wallets[random.Next(wallets.Count)];
            var amount = random.Next(1, 100_000) / 100m;

            var result = random.Next(10) switch
            {
                < 3 => LedgerTransaction.Deposit(settlement, wallet, Lira(amount), Actor, Now),
                < 9 => Transfer(wallet, other, amount),
                _ when ledger.Count > 0 => LedgerTransaction.Reverse(
                    ledger[random.Next(ledger.Count)], [settlement, .. wallets], "Random", Actor, Now),
                _ => LedgerErrors.TransactionNotFound,
            };

            if (result.IsSuccess)
            {
                ledger.Add(result.Value);
            }
            else
            {
                refused++;
            }
        }

        var entries = ledger.SelectMany(transaction => transaction.Entries).ToList();

        // Both outcomes have to occur often, otherwise the test proves nothing.
        ledger.Count.ShouldBeGreaterThan(1_000);
        refused.ShouldBeGreaterThan(500);

        entries.Sum(entry => entry.Amount.Amount).ShouldBe(0);
        foreach (var wallet in wallets)
        {
            wallet.Balance.Amount.ShouldBeGreaterThanOrEqualTo(0);
            wallet.Balance.Amount.ShouldBe(
                entries.Where(entry => entry.AccountId == wallet.Id).Sum(entry => entry.Amount.Amount));
        }
    }
}
