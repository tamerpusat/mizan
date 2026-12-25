using System.Net.Http.Json;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Application.TopUps.StartTopUp;

namespace Mizan.Banking.Tests.TopUps;

public sealed class LostPaymentReportTests(ImpatientBankingApi api, FakeBank bank) : IClassFixture<ImpatientBankingApi>
{
    /// <summary>The customer has paid, and nobody has said so. They would be right to be angry.</summary>
    [Fact]
    public async Task If_the_bank_does_not_report_a_payment_it_is_asked_until_it_knows()
    {
        // Whatever it says first, it is not the end. All of them at once, because each takes a few seconds.
        FakeBank.Answer[] first =
        [
            FakeBank.Write(HttpStatusCode.NotFound, "{}"),
            FakeBank.Say("open"),
            FakeBank.HangUp,
            FakeBank.Write(HttpStatusCode.InternalServerError, "{}"),
            FakeBank.Say("levitating"),
        ];

        foreach (var started in await Task.WhenAll(first.Select(answer => StartAsync(answer, FakeBank.Say("succeeded")))))
        {
            await api.Ledger.HearAsync<DepositMoney>(command => command.TopUpId == started.Id);
            bank.CountQuestionsAbout(started.Id).ShouldBe(2);
        }
    }

    private async Task<StartedTopUp> StartAsync(params FakeBank.Answer[] answers)
    {
        var response = await api.StartTopUpAsync(await api.HearAboutWalletAsync(), 10);
        response.EnsureSuccessStatusCode();
        var started = (await response.Content.ReadFromJsonAsync<StartedTopUp>(TestContext.Current.CancellationToken))!;
        bank.WillAnswer(started.Id.ToString(), answers);
        return started;
    }
}
