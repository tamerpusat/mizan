namespace Mizan.Banking.Tests.Payouts;

public sealed class OutageTests(BankingApi api, FakeBank bank) : IClassFixture<BankingApi>
{
    /// <summary>
    /// Whoever asks a bank that is down makes it only harder for it to come back. After a few failures in a row, nobody
    /// asks it for a moment, and nothing is lost: every payout knows when it is its turn again.
    /// </summary>
    [Fact]
    public async Task A_bank_that_is_down_is_left_alone_for_a_while()
    {
        var ibans = Enumerable.Range(0, 30).Select(_ => BankingApi.NewIban()).ToList();
        foreach (var iban in ibans)
        {
            bank.WillAnswer(iban, FakeBank.Write(HttpStatusCode.ServiceUnavailable, "{}"));
            await api.HearAboutWithdrawalAsync(iban);
        }

        await Eventually.GetAsync(() => Task.FromResult(CountAsked()), count => count >= 5);
        await Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        CountAsked().ShouldBeLessThan(15);

        int CountAsked() => ibans.Sum(iban => bank.OrdersFor(iban).Count);
    }
}
