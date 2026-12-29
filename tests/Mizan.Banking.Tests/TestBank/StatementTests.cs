extern alias testBank;

using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using Mizan.Banking.Domain.Statements;
using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Infrastructure;

namespace Mizan.Banking.Tests.TestBank;

/// <summary>
/// The service and the test bank share no code. So this shows that each of them understands ISO 20022, and not only that both
/// have the same misunderstanding of it.
/// </summary>
public sealed class StatementTests(PostgresServer server)
{
    private const string Secret = "secret of the tests";
    private const string ApiKey = "key of the tests";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task What_has_moved_stands_on_the_statement()
    {
        await using var bank = Open(journal: string.Empty);
        var (paid, declined, secret, promised) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (transferred, twice, closed) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await PayAsync(bank, paid, 250.75m, "Reliable");
        await PayAsync(bank, declined, 10, "Closed");
        await PayAsync(bank, secret, 20, "KeepsSilent");
        await PayAsync(bank, promised, 30, "OnlyPromises");
        await TransferAsync(bank, transferred, 60, "TR450099900000000000000001");
        await TransferAsync(bank, twice, 70, "TR770099900000000000000007");
        await TransferAsync(bank, closed, 80, "TR180099900000000000000002");

        var lines = await Eventually.GetAsync(() => ReadAsync(bank), lines => lines.Count >= 5);
        lines.Select(line => (line.Reference, line.Amount)).ShouldBe(
            [(paid, 250.75m), (secret, 20), (transferred, -60), (twice, -70), (twice, -70)], ignoreOrder: true);
        lines.Select(line => line.Id).ShouldBeUnique();
    }

    /// <summary>Otherwise the ledger would miss all the money as soon as somebody starts the containers again.</summary>
    [Fact]
    public async Task The_test_bank_forgets_nothing_when_it_is_started_again()
    {
        var journal = await server.CreateEmptyDatabaseAsync();
        var (paid, transferred) = (Guid.NewGuid(), Guid.NewGuid());
        await using (var bank = Open(journal, timeToPay: TimeSpan.FromHours(1)))
        {
            await PayAsync(bank, paid, 250.75m, "Reliable");
            await TransferAsync(bank, transferred, 60, "TR450099900000000000000001");
        }

        await using var again = Open(journal);

        var lines = await Eventually.GetAsync(() => ReadAsync(again), lines => lines.Count >= 2);
        lines.Select(line => (line.Reference, line.Amount)).ShouldBe([(paid, 250.75m), (transferred, -60)]);
        (await again.CreateClient().SendAsync(Ask($"/v1/payments/{paid}"), Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Nobody_can_know_what_will_happen_tomorrow()
    {
        await using var bank = Open(journal: string.Empty);

        var response = await bank.CreateClient().SendAsync(Ask($"/v1/statements/{Today.AddDays(1):yyyy-MM-dd}"), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).DateTime);

    private static WebApplicationFactory<testBank::Mizan.TestBank.Bank> Open(string journal, TimeSpan? timeToPay = null) =>
        new WebApplicationFactory<testBank::Mizan.TestBank.Bank>().WithWebHostBuilder(builder => builder
            .UseSetting("Bank:Secret", Secret)
            .UseSetting("Bank:ApiKey", ApiKey)
            .UseSetting("Bank:TimeToPay", (timeToPay ?? TimeSpan.Zero).ToString())
            .UseSetting("ConnectionStrings:Journal", journal));

    /// <summary>Reads it in the same way as the service does.</summary>
    private static async Task<IReadOnlyList<StatementLine>> ReadAsync(WebApplicationFactory<testBank::Mizan.TestBank.Bank> bank)
    {
        var response = await bank.CreateClient().SendAsync(Ask($"/v1/statements/{Today:yyyy-MM-dd}"), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var statements = await StatementReader.ReadAsync(await response.Content.ReadAsStreamAsync(Cancellation), Cancellation);
        statements.Select(statement => statement.Currency).ShouldBe(Currency.Supported, ignoreOrder: true);
        return statements.Single(statement => statement.Currency == Currency.Try).Lines;
    }

    private static HttpRequestMessage Ask(string url) =>
        new(HttpMethod.Get, url) { Headers = { Authorization = new("Bearer", ApiKey) } };

    private static async Task TransferAsync(
        WebApplicationFactory<testBank::Mizan.TestBank.Bank> bank, Guid reference, decimal amount, string iban)
    {
        using var request = Ask("/v1/transfers");
        request.Method = HttpMethod.Post;
        request.Content = JsonContent.Create(new { reference, amount, currency = "TRY", iban, name = "Ayşe Yılmaz" });
        (await bank.CreateClient().SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    private static async Task PayAsync(
        WebApplicationFactory<testBank::Mizan.TestBank.Bank> bank, Guid reference, decimal amount, string habit)
    {
        var page = new PaymentPage(Options.Create(
            new BankOptions { PaymentPage = "/pay", ReturnTo = "/", Secret = Secret }));
        var link = page.AddressFor(TopUp.Restore(
            reference,
            walletId: Guid.NewGuid(),
            ownerId: Guid.NewGuid(),
            Money.Of(amount, Currency.Try),
            DateTimeOffset.UtcNow,
            TopUpStatus.Started,
            nextStepAt: null,
            finishedAt: null));
        using var form = new FormUrlEncodedContent([new("decision", "pay"), new("habit", habit)]);
        var browser = bank.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        (await browser.PostAsync(link, form, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
    }
}
