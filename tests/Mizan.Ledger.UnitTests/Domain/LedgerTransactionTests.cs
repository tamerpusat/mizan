using Mizan.Ledger.Domain.Bank;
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
        raised.ShouldBe(new MoneyTransferred(
            raised.EventId, Now, transaction.Id, Lira(40), source.Identity, destination.Identity));
        transaction.DequeueDomainEvents().ShouldBeEmpty();
    }

    [Fact]
    public void Deposit_is_balanced_by_the_settlement_account()
    {
        var settlement = Settlement();
        var wallet = WalletWith(0);

        var transaction = Deposit(settlement, wallet, 250);

        wallet.Balance.ShouldBe(Lira(250));
        transaction.Entries.ShouldBe(
        [
            new LedgerEntry(settlement.Id, Lira(-250), BalanceAfter: null),
            new LedgerEntry(wallet.Id, Lira(250), Lira(250)),
        ]);
    }

    /// <summary>It has arrived at the bank. To refuse it here would only mean that nobody knows whose it is.</summary>
    [Fact]
    public void Money_that_has_arrived_is_booked_even_if_the_wallet_is_frozen()
    {
        var wallet = WalletWith(0, status: WalletStatus.Frozen);

        Deposit(Settlement(), wallet, 10);

        wallet.Balance.ShouldBe(Lira(10));
    }

    [Fact]
    public void Money_in_another_currency_must_have_been_meant_for_another_wallet() =>
        Should.Throw<InvalidOperationException>(() => Deposit(Settlement(), WalletWith(0, Currency.Eur), 10));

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
        reversal.FollowUpOf.ShouldBe(original.Id);
    }

    [Fact]
    public void Reversal_works_on_frozen_wallets()
    {
        var source = WalletWith(100);
        var destination = WalletWith(0);
        var original = Transfer(source, destination, 60).Value;
        destination.Freeze(Now);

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
    public void Withdrawal_leaves_the_wallet_at_once_and_is_on_its_way()
    {
        var house = House();
        var wallet = WalletWith(500);

        var withdrawal = Withdraw(wallet, house, 120).Value;

        wallet.Balance.ShouldBe(Lira(380));
        withdrawal.Entries.ShouldBe(
        [
            new LedgerEntry(wallet.Id, Lira(-120), Lira(380)),
            new LedgerEntry(house.InTransit.Id, Lira(120), BalanceAfter: null),
        ]);
    }

    [Fact]
    public void Withdrawal_only_keeps_what_the_customer_needs_to_recognise_the_account() =>
        Withdraw(WalletWith(500), House(), 120).Value.Description.ShouldBe("TR33 … 1326");

    [Fact]
    public void Withdrawal_follows_the_same_rules_as_any_other_payment()
    {
        Withdraw(WalletWith(100), House(), 100.01m).Error.ShouldBe(WalletErrors.InsufficientFunds);
        Withdraw(WalletWith(100, status: WalletStatus.Frozen), House(), 10).Error.ShouldBe(WalletErrors.Frozen);
        Withdraw(WalletWith(1_000, dailyLimit: 1_000), House(), 400, alreadySent: 600).IsSuccess.ShouldBeTrue();
        Withdraw(WalletWith(1_000, dailyLimit: 1_000), House(), 400.01m, alreadySent: 600)
            .Error.Code.ShouldBe("Transfer.DailyLimitExceeded");
    }

    [Fact]
    public void Money_that_the_bank_has_paid_out_has_left_the_house()
    {
        var house = House();
        var wallet = WalletWith(500);
        var withdrawal = Withdraw(wallet, house, 120).Value;

        var payout = LedgerTransaction.PayOut(withdrawal, wallet, house, Now);

        wallet.Balance.ShouldBe(Lira(380));
        payout.FollowUpOf.ShouldBe(withdrawal.Id);
        payout.Entries.ShouldBe(
        [
            new LedgerEntry(house.InTransit.Id, Lira(-120), BalanceAfter: null),
            new LedgerEntry(house.Settlement.Id, Lira(120), BalanceAfter: null),
        ]);
    }

    /// <summary>It belongs to the customer, whatever else is wrong with the wallet.</summary>
    [Fact]
    public void Money_that_the_bank_cannot_pay_out_comes_back_even_to_a_frozen_wallet()
    {
        var house = House();
        var wallet = WalletWith(500);
        var withdrawal = Withdraw(wallet, house, 120).Value;
        wallet.Freeze(Now);

        var returned = LedgerTransaction.Return(withdrawal, wallet, house, "AccountClosed", Now);

        wallet.Balance.ShouldBe(Lira(500));
        returned.FollowUpOf.ShouldBe(withdrawal.Id);
        returned.Description.ShouldBe(withdrawal.Description);
    }

    [Fact]
    public void Nothing_but_a_withdrawal_can_be_paid_out()
    {
        var (source, destination) = (WalletWith(100), WalletWith(0));
        var transfer = Transfer(source, destination, 60).Value;

        Should.Throw<InvalidOperationException>(() => LedgerTransaction.PayOut(transfer, source, House(), Now));
    }

    /// <summary>
    /// What came from a bank is still there, and the bank may be paying out a withdrawal at this very moment. To change the
    /// ledger would not change any of that.
    /// </summary>
    [Fact]
    public void Nothing_but_a_transfer_can_be_reversed()
    {
        var house = House();
        var (ayse, baris) = (WalletWith(500), WalletWith(0));
        var withdrawal = Withdraw(ayse, house, 120).Value;
        LedgerTransaction[] others =
        [
            Deposit(house.Settlement, ayse, 10),
            withdrawal,
            LedgerTransaction.PayOut(withdrawal, ayse, house, Now),
            LedgerTransaction.Return(withdrawal, ayse, house, "AccountClosed", Now),
            LedgerTransaction.Reverse(Transfer(ayse, baris, 60).Value, [ayse, baris], "Mistake", Actor, Now).Value,
        ];

        foreach (var transaction in others)
        {
            LedgerTransaction.Reverse(transaction, [ayse, baris], "Mistake", Actor, Now)
                .Error.ShouldBe(LedgerErrors.NotReversible, transaction.Type.ToString());
        }

        ayse.Balance.ShouldBe(Lira(510));
    }

    [Fact]
    public void Money_that_the_bank_does_not_have_leaves_the_wallet_again()
    {
        var settlement = Settlement();
        var wallet = WalletWith(40);
        var deposit = Deposit(settlement, wallet, 60);
        wallet.Freeze(Now);

        var taken = LedgerTransaction
            .TakeBack(deposit, MissingAtBank(deposit), settlement, wallet, "It has never come", Actor, Now).Value;

        wallet.Balance.ShouldBe(Lira(40));
        (taken.Type, taken.FollowUpOf, taken.Description).ShouldBe((TransactionType.Reversal, deposit.Id, "It has never come"));
    }

    /// <summary>To take back what is there after all would mean to keep it for ourselves.</summary>
    [Fact]
    public void Only_a_statement_of_the_bank_can_prove_that_money_is_missing()
    {
        var settlement = Settlement();
        var wallet = WalletWith(0);
        var deposit = Deposit(settlement, wallet, 60);
        BankDifference?[] noProof =
        [
            null,
            MissingAtBank(Deposit(settlement, wallet, 60)),
            new(deposit.Id, AtBank: Lira(10), InLedger: Lira(60)),
            new(deposit.Id, AtBank: Lira(120), InLedger: Lira(60)),
        ];

        foreach (var difference in noProof)
        {
            LedgerTransaction.TakeBack(deposit, difference, settlement, wallet, "Mistake", Actor, Now)
                .Error.ShouldBe(BankErrors.NotMissing, $"{difference}");
        }
    }

    [Fact]
    public void Nothing_but_a_deposit_can_be_taken_back()
    {
        var (ayse, baris) = (WalletWith(100), WalletWith(0));
        var transfer = Transfer(ayse, baris, 60).Value;

        LedgerTransaction.TakeBack(transfer, MissingAtBank(transfer), Settlement(), baris, "Mistake", Actor, Now)
            .Error.ShouldBe(LedgerErrors.NotReversible);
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
        var house = House();
        var wallets = Enumerable.Range(0, 6).Select(_ => WalletWith(0, dailyLimit: 1_000_000)).ToList();
        var ledger = new List<LedgerTransaction>();
        var deposits = new List<LedgerTransaction>();
        var onTheirWay = new List<(LedgerTransaction Withdrawal, Wallet From)>();
        var refused = 0;

        for (var i = 0; i < 5_000; i++)
        {
            var wallet = wallets[random.Next(wallets.Count)];
            var other = wallets[random.Next(wallets.Count)];
            var amount = random.Next(1, 100_000) / 100m;

            var result = random.Next(20) switch
            {
                < 6 => Deposit(house.Settlement, wallet, amount),
                < 14 => Transfer(wallet, other, amount),
                < 16 => Withdraw(wallet, house, amount),
                < 17 when deposits.Count > 0 => TakeBack(random.Next(deposits.Count)),
                < 18 when onTheirWay.Count > 0 => Finish(random.Next(onTheirWay.Count), isPaidOut: random.Next(2) == 0),
                _ when ledger.Count > 0 => LedgerTransaction.Reverse(
                    ledger[random.Next(ledger.Count)], wallets, "Random", Actor, Now),
                _ => LedgerErrors.TransactionNotFound,
            };

            if (result.IsSuccess)
            {
                ledger.Add(result.Value);
                if (result.Value.Type == TransactionType.Withdrawal)
                {
                    onTheirWay.Add((result.Value, wallet));
                }

                if (result.Value.Type == TransactionType.Deposit)
                {
                    deposits.Add(result.Value);
                }
            }
            else
            {
                refused++;
            }
        }

        var entries = ledger.SelectMany(transaction => transaction.Entries).ToList();

        // Both outcomes have to occur often, otherwise the test proves nothing.
        ledger.Count.ShouldBeGreaterThan(1_000);
        refused.ShouldBeGreaterThan(300);

        entries.Sum(entry => entry.Amount.Amount).ShouldBe(0);
        onTheirWay.Count.ShouldBeGreaterThan(0);
        SumOf(house.InTransit).ShouldBe(onTheirWay.Sum(item => item.Withdrawal.Amount.Amount));
        foreach (var wallet in wallets)
        {
            wallet.Balance.Amount.ShouldBeGreaterThanOrEqualTo(0);
            wallet.Balance.Amount.ShouldBe(SumOf(wallet));
        }

        decimal SumOf(LedgerAccount account) =>
            entries.Where(entry => entry.AccountId == account.Id).Sum(entry => entry.Amount.Amount);

        // That can be refused, if the money has already been spent.
        Result<LedgerTransaction> TakeBack(int index)
        {
            var deposit = deposits[index];
            deposits.RemoveAt(index);
            var owner = wallets.Single(wallet => deposit.Entries.Any(entry => entry.AccountId == wallet.Id));
            return LedgerTransaction.TakeBack(
                deposit, MissingAtBank(deposit), house.Settlement, owner, "Random", Actor, Now);
        }

        LedgerTransaction Finish(int index, bool isPaidOut)
        {
            var (withdrawal, from) = onTheirWay[index];
            onTheirWay.RemoveAt(index);
            return isPaidOut
                ? LedgerTransaction.PayOut(withdrawal, from, house, Now)
                : LedgerTransaction.Return(withdrawal, from, house, "AccountClosed", Now);
        }
    }
}
