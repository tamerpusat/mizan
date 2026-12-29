using Mizan.Ledger.Domain.Bank;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;

namespace Mizan.Ledger.UnitTests.Domain;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 30, 0, TimeSpan.Zero);

    public static readonly Guid Actor = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static Money Lira(decimal amount) => Money.Of(amount, Currency.Try);

    /// <summary>The example from the registry of all IBAN formats.</summary>
    public static readonly Iban BankAccount = Iban.Parse("TR330006100519786457841326").Value;

    public static SettlementAccount Settlement(Currency? currency = null) => new(Guid.NewGuid(), currency ?? Currency.Try);

    public static HouseAccounts House() => new(Settlement(), new InTransitAccount(Guid.NewGuid(), Currency.Try));

    public static Wallet WalletWith(
        decimal balance,
        Currency? currency = null,
        WalletStatus status = WalletStatus.Active,
        decimal dailyLimit = Wallet.DefaultDailyTransferLimit,
        string owner = "Test Customer")
    {
        currency ??= Currency.Try;
        return Wallet.Restore(
            Guid.NewGuid(),
            WalletNumber.Generate(),
            new WalletOwner(Guid.NewGuid(), owner),
            Money.Of(balance, currency),
            Money.Of(dailyLimit, currency),
            status,
            frozenForCase: null,
            riskRequestedAt: null,
            Now);
    }

    /// <summary>What the comparison finds if the bank does not have the money.</summary>
    public static BankDifference MissingAtBank(LedgerTransaction deposit) =>
        new(deposit.Id, AtBank: Money.Zero(deposit.Amount.Currency), InLedger: deposit.Amount);

    public static Result<LedgerTransaction> Transfer(
        Wallet source, Wallet destination, decimal amount, decimal alreadySent = 0) =>
        LedgerTransaction.Transfer(
            source,
            destination,
            Money.Of(amount, source.Currency),
            Money.Of(alreadySent, source.Currency),
            description: null,
            Actor,
            Now);

    public static LedgerTransaction Deposit(SettlementAccount settlement, Wallet wallet, decimal amount) =>
        LedgerTransaction.Deposit(Guid.NewGuid(), settlement, wallet, Money.Of(amount, settlement.Currency), Now);

    public static Result<LedgerTransaction> Withdraw(
        Wallet wallet, HouseAccounts house, decimal amount, decimal alreadySent = 0) =>
        LedgerTransaction.Withdraw(
            wallet, house.InTransit, BankAccount, Lira(amount), Lira(alreadySent), Actor, Now);
}
