using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases.Messaging;
using NSubstitute;
using static Mizan.Ledger.UnitTests.Domain.TestData;

namespace Mizan.Ledger.UnitTests.Application;

/// <summary>What the other services hear when something happens in the ledger.</summary>
public sealed class EventPublisherTests
{
    private readonly Wallet _ayse = WalletWith(100, owner: "Ayşe Yılmaz");
    private readonly Wallet _baris = WalletWith(100, owner: "Barış Demir");

    [Fact]
    public void A_deposit()
    {
        var deposit = Deposit(Settlement(), _ayse, 250);

        PublishedFor(deposit).ShouldBe(new MoneyDepositedMessage(deposit.Id, 250, "TRY", Told(_ayse)));
    }

    [Fact]
    public void A_deposit_that_is_taken_back()
    {
        var house = Settlement();
        var deposit = Deposit(house, _ayse, 250);

        var taken = LedgerTransaction
            .TakeBack(deposit, MissingAtBank(deposit), house, _ayse, "It has never come", Actor, Now).Value;

        PublishedFor(taken).ShouldBe(new DepositTakenBackMessage(taken.Id, 250, "TRY", Told(_ayse)));
    }

    [Fact]
    public void A_transfer()
    {
        var transfer = Transfer(_ayse, _baris, 40).Value;

        PublishedFor(transfer).ShouldBe(new MoneyTransferredMessage(transfer.Id, 40, "TRY", Told(_ayse), Told(_baris)));
    }

    /// <summary>The money goes the other way, so the one who had received it is "from" now.</summary>
    [Fact]
    public void A_transfer_that_is_reversed()
    {
        var transfer = Transfer(_ayse, _baris, 40).Value;

        var reversal = LedgerTransaction.Reverse(transfer, [_ayse, _baris], "Sent twice", Actor, Now).Value;

        PublishedFor(reversal).ShouldBe(
            new TransactionReversedMessage(reversal.Id, transfer.Id, 40, "TRY", Told(_baris), Told(_ayse)));
    }

    /// <summary>Whoever has to pay the money out needs the whole number of the account, and nobody else gets it.</summary>
    [Fact]
    public void A_withdrawal_and_what_the_bank_makes_of_it()
    {
        var house = House();
        var withdrawal = Withdraw(_ayse, house, 40).Value;
        PublishedFor(withdrawal).ShouldBe(
            new WithdrawalRequestedMessage(withdrawal.Id, 40, "TRY", Told(_ayse), "TR330006100519786457841326"));

        PublishedFor(LedgerTransaction.PayOut(withdrawal, _ayse, house, Now)).ShouldBe(
            new WithdrawalCompletedMessage(withdrawal.Id, 40, "TRY", Told(_ayse)));

        PublishedFor(LedgerTransaction.Return(withdrawal, _ayse, house, "AccountClosed", Now)).ShouldBe(
            new WithdrawalReturnedMessage(withdrawal.Id, 40, "TRY", Told(_ayse), "AccountClosed"));
    }

    [Fact]
    public void A_new_wallet()
    {
        var owner = User.Register(new EmailAddress("ayse@mizan.test"), "Ayşe Yılmaz", "hash", UserRole.Customer, Now);

        var wallet = Wallet.Open(owner, Currency.Eur, Now);

        PublishedFor(wallet).ShouldBe(new WalletOpenedMessage(Told(wallet), "EUR"));
    }

    [Fact]
    public void A_wallet_that_is_frozen_and_unfrozen_again()
    {
        _ayse.Freeze(Now);
        PublishedFor(_ayse).ShouldBe(new WalletFrozenMessage(Told(_ayse), "TRY"));

        _ayse.Unfreeze(Now);
        PublishedFor(_ayse).ShouldBe(new WalletUnfrozenMessage(Told(_ayse), "TRY"));
    }

    private static WalletInMessage Told(Wallet wallet) =>
        new(wallet.Id, wallet.Number.Value, wallet.Owner.Id, wallet.Owner.Name);

    private static object PublishedFor(AggregateRoot changed)
    {
        var sender = Substitute.For<IMessageSender>();

        new EventPublisher(sender).Publish(changed);

        var sent = sender.ReceivedCalls().ShouldHaveSingleItem().GetArguments();
        var context = sent[1].ShouldBeOfType<MessageContext>();
        context.Id.ShouldNotBe(Guid.Empty);
        context.OccurredAt.ShouldBe(Now);
        return sent[0]!;
    }
}
