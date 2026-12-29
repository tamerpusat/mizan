extern alias testBank;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Infrastructure;

namespace Mizan.Banking.Tests.TestBank;

/// <summary>
/// The service and the test bank share no code, and each of them has its own idea of how to sign something. Here the two
/// meet. It also shows what a real bank would do with a link that somebody has changed.
/// </summary>
public sealed class PaymentLinkTests : IDisposable
{
    private const string Secret = "secret of the tests";

    private readonly WebApplicationFactory<testBank::Mizan.TestBank.Bank> _bank =
        new WebApplicationFactory<testBank::Mizan.TestBank.Bank>()
            .WithWebHostBuilder(builder => builder
                .UseSetting("Bank:Secret", Secret)
                .UseSetting("ConnectionStrings:Journal", string.Empty));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _bank.Dispose();

    [Fact]
    public async Task A_link_of_ours_leads_to_the_payment()
    {
        var response = await _bank.CreateClient().GetAsync(LinkFor(1_250.50m), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Cancellation)).ShouldContain("1.250,50 TRY");
    }

    [Theory]
    [InlineData("amount=1250.50", "amount=1.50")]
    [InlineData("currency=TRY", "currency=USD")]
    [InlineData("return=%2F", "return=%2F%2Fthief.test%2F")]
    [InlineData("&signature=", "&signature=0")]
    [InlineData("&signature=", "&forged=")]
    public async Task Whoever_changes_the_link_cannot_pay(string original, string changed)
    {
        var link = LinkFor(1_250.50m);
        link.ShouldContain(original);
        var forged = link.Replace(original, changed, StringComparison.Ordinal);

        (await _bank.CreateClient().GetAsync(forged, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await PayAsync(forged)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Whoever_comes_too_late_cannot_pay_either() =>
        (await PayAsync(LinkFor(10, startedAt: DateTimeOffset.UtcNow - TopUp.TimeToPay))).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task Whoever_has_paid_comes_back_to_us()
    {
        var response = await PayAsync(LinkFor(10));

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldStartWith("/?topUp=");
    }

    private static string LinkFor(decimal amount, DateTimeOffset? startedAt = null)
    {
        var page = new PaymentPage(Options.Create(
            new BankOptions { PaymentPage = "/pay", ReturnTo = "/", Secret = Secret }));

        return page.AddressFor(TopUp.Restore(
            Guid.NewGuid(),
            walletId: Guid.NewGuid(),
            ownerId: Guid.NewGuid(),
            Money.Of(amount, Currency.Try),
            startedAt ?? DateTimeOffset.UtcNow,
            TopUpStatus.Started,
            nextStepAt: null,
            finishedAt: null));
    }

    private async Task<HttpResponseMessage> PayAsync(string link)
    {
        using var form = new FormUrlEncodedContent([new("decision", "pay"), new("habit", "LosesReport")]);
        var browser = _bank.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        return await browser.PostAsync(link, form, Cancellation);
    }
}
