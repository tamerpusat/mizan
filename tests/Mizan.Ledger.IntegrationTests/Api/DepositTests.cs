using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using static Mizan.Testing.Contract;

namespace Mizan.Ledger.IntegrationTests.Api;

/// <summary>What the ledger does when money has arrived at the bank, and what it needs to hear about that.</summary>
public sealed class DepositTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    private const string Command = "ledger.commands.deposit-money.v1";

    private static readonly Guid Wallet = new("a5e00000-0000-4000-8000-000000000001");
    private static readonly Guid TopUp = new("70b0b000-0000-4000-8000-000000000008");

    private readonly Contract _contract = new(receiver: "ledger", sender: "banking");

    [Fact]
    public async Task Money_that_has_arrived_at_the_bank_is_in_the_wallet()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);

        await _contract.NeedsAsync(
            "money that has arrived",
            Command,
            new { topUpId = Id(TopUp), walletId = Id(Wallet), amount = Amount(250.75m), currency = Currency("TRY") },
            (name, body) => api.ReceiveAsync(
                name, body.Replace($"{Wallet}", $"{ayse.WalletId}", StringComparison.Ordinal), DateTimeOffset.UtcNow));

        var told = await api.Listener.HearAsync<MoneyDepositedMessage>(about => about.TransactionId == TopUp);
        (told.Amount, told.Currency, told.To.WalletId).ShouldBe((250.75m, "TRY", ayse.WalletId));
        var line = (await ayse.GetStatementAsync()).Lines[0];
        (line.Type, line.TransactionId, line.Amount, line.BalanceAfter).ShouldBe(("Deposit", TopUp, 250.75m, 350.75m));
    }

    /// <summary>
    /// The two orders have different ids, so the inbox does not notice. Whoever sends them has seen the money arrive twice,
    /// but it is the same money.
    /// </summary>
    [Fact]
    public async Task What_has_arrived_once_is_booked_once()
    {
        var ayse = await api.NewCustomerAsync();
        var topUp = Guid.NewGuid();

        await OrderAsync(topUp, ayse, 60);
        await OrderAsync(topUp, ayse, 60);
        await WaitUntilAllIsDoneAsync();

        (await ayse.GetBalanceAsync()).ShouldBe(60);
    }

    /// <summary>One order that nobody can carry out must not hold up the others.</summary>
    [Fact]
    public async Task What_belongs_to_nobody_waits_for_a_person()
    {
        var ayse = await api.NewCustomerAsync();

        await OrderAsync(Guid.NewGuid(), ayse with { WalletId = Guid.NewGuid() }, 60);
        await OrderAsync(Guid.NewGuid(), ayse, 40);
        await WaitUntilAllIsDoneAsync();

        (await ayse.GetBalanceAsync()).ShouldBe(40);
    }

    private Task OrderAsync(Guid topUp, Customer customer, decimal amount) => api.ReceiveAsync(
        Command,
        $$"""{ "topUpId": "{{topUp}}", "walletId": "{{customer.WalletId}}", "amount": {{amount}}, "currency": "TRY" }""",
        DateTimeOffset.UtcNow);

    /// <summary>They are done one after the other. When another deposit is done, all earlier ones have had their chance.</summary>
    private async Task WaitUntilAllIsDoneAsync()
    {
        var witness = Guid.NewGuid();
        await OrderAsync(witness, await api.NewCustomerAsync(), 1);
        await api.Listener.HearAsync<MoneyDepositedMessage>(about => about.TransactionId == witness);
    }
}
