using Mizan.Risk.Application.Messages;
using static Mizan.Risk.Tests.RiskApi;
using static Mizan.Testing.Contract;

namespace Mizan.Risk.Tests;

/// <summary>What this service needs to hear from others, and whether they get from it what they need.</summary>
public sealed class ContractTests(RiskApi api) : IClassFixture<RiskApi>
{
    private static readonly WalletInMessage Can =
        new(new("ca700000-0000-4000-8000-000000000003"), "MZ-0000-0000-0003", "Can Demir");

    private static readonly DateTimeOffset Morning = DateTimeOffset.UtcNow.AddHours(-3);

    private readonly Contract _contract = new(receiver: "risk", sender: "ledger");

    [Fact]
    public async Task A_transfer_counts_for_both_wallets()
    {
        await _contract.NeedsAsync(
            "a transfer",
            "ledger.events.money-transferred.v1",
            new
            {
                transactionId = Id(new("7a75f000-0000-4000-8000-000000000004")),
                amount = Amount(15_000),
                currency = Currency("TRY"),
                from = WalletOf(NewWalletWithFixedId("a5e00000-0000-4000-8000-000000000001", "Ayşe Yılmaz")),
                to = WalletOf(Can),
            },
            (name, body) => api.ReceiveAsync(name, body, Morning));
        await api.HearAboutTransferAsync(Can, NewWallet(), 15_000, Morning.AddMinutes(1));

        var suspicion = await api.WaitForCaseAsync(Can);
        (suspicion.Received, suspicion.Sent, suspicion.OwnerName).ShouldBe((15_000m, 15_000m, "Can Demir"));
    }

    [Fact]
    public async Task A_withdrawal_counts_as_money_that_is_gone()
    {
        var deniz = new WalletInMessage(new("de712000-0000-4000-8000-000000000007"), "MZ-0000-0000-0007", "Deniz Kaya");
        await api.HearAboutTransferAsync(NewWallet(), deniz, 15_000, Morning);

        await _contract.NeedsAsync(
            "a withdrawal",
            "ledger.events.withdrawal-requested.v1",
            new
            {
                transactionId = Id(new("71d4a000-0000-4000-8000-000000000006")),
                amount = Amount(14_000),
                currency = Currency("TRY"),
                from = WalletOf(deniz),
            },
            (name, body) => api.ReceiveAsync(name, body, Morning.AddMinutes(1)));

        var suspicion = await api.WaitForCaseAsync(deniz);
        (suspicion.Received, suspicion.Sent, suspicion.OwnerName).ShouldBe((15_000m, 14_000m, "Deniz Kaya"));
    }

    [Fact]
    public async Task The_ledger_gets_everything_that_it_needs_to_follow()
    {
        var wallet = NewWallet();
        await api.HearAboutTransferAsync(NewWallet(), wallet, 15_000, Morning);
        await api.HearAboutTransferAsync(wallet, NewWallet(), 15_000, Morning.AddMinutes(1));
        var suspicion = await api.WaitForCaseAsync(wallet);
        (await api.DecideAsync(suspicion.Id, "dismiss")).EnsureSuccessStatusCode();

        ShouldBeKeptBy("risk", new Dictionary<string, ReceivedMessage>
        {
            ["a wallet that has to be frozen"] = await api.Ledger.HearAsWrittenAsync<FreezeWallet>(
                command => command.CaseId == suspicion.Id),
            ["a wallet that can be used again"] = await api.Ledger.HearAsWrittenAsync<UnfreezeWallet>(
                command => command.CaseId == suspicion.Id),
        });
    }

    private static object WalletOf(WalletInMessage wallet) => new
    {
        walletId = Id(wallet.WalletId),
        walletNumber = Text(wallet.WalletNumber),
        ownerName = Text(wallet.OwnerName),
    };

    private static WalletInMessage NewWalletWithFixedId(string id, string owner) =>
        new(new(id), "MZ-0000-0000-0001", owner);
}
