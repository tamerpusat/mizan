using System.Net.Http.Json;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Application.TopUps.StartTopUp;

namespace Mizan.Banking.Tests;

/// <summary>The ledger has written down what it needs to hear from this service. This is what the service really says.</summary>
public sealed class ContractTests(BankingApi api, FakeBank bank) : IClassFixture<BankingApi>
{
    [Fact]
    public async Task The_messages_have_everything_that_the_ledger_needs()
    {
        var (good, bad) = (BankingApi.NewIban(), BankingApi.NewIban());
        bank.WillAnswer(good, FakeBank.Say("executed"));
        bank.WillAnswer(bad, FakeBank.Say("rejected", "AC04"));
        var paidOut = await api.HearAboutWithdrawalAsync(good);
        var returned = await api.HearAboutWithdrawalAsync(bad);
        var started = await api.StartTopUpAsync(await api.HearAboutWalletAsync(), 250.75m);
        var topUp = (await started.Content.ReadFromJsonAsync<StartedTopUp>(TestContext.Current.CancellationToken))!;
        await api.ReportAsync("payment.succeeded", new { reference = topUp.Id });

        Contract.ShouldBeKeptBy("banking", new Dictionary<string, ReceivedMessage>
        {
            ["a withdrawal that was paid out"] =
                await HearAsync<CompleteWithdrawal>(command => command.TransactionId == paidOut),
            ["a withdrawal that could not be paid out"] =
                await HearAsync<ReturnWithdrawal>(command => command.TransactionId == returned),
            ["money that has arrived"] =
                await HearAsync<DepositMoney>(command => command.TopUpId == topUp.Id),
        });

        Task<ReceivedMessage> HearAsync<T>(Func<T, bool> matches) => api.Ledger.HearAsWrittenAsync(matches);
    }
}
