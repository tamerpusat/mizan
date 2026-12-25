using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;

namespace Mizan.Banking.Tests.Payouts;

/// <summary>The address to which the bank reports is open to the whole internet.</summary>
public sealed class ReportTests(BankingApi api) : IClassFixture<BankingApi>
{
    [Fact]
    public void Nothing_else_can_be_reached_without_signing_in() =>
        api.Services.GetEndpointsWithoutSignIn().ShouldBe(
            ["/health/live", "/health/ready", "/webhooks/bank"], ignoreOrder: true);

    [Fact]
    public async Task Whoever_is_not_the_bank_is_turned_away()
    {
        var before = await CountReportsAsync();

        var response = await api.ReportAsync("transfer.executed", new { reference = Guid.NewGuid() }, secret: "a guess");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await CountReportsAsync()).ShouldBe(before);
    }

    /// <summary>It repeats every report to which it has not got an answer, and an answer can get lost.</summary>
    [Fact]
    public async Task What_the_bank_repeats_is_stored_once()
    {
        var (before, id, transfer) = (await CountReportsAsync(), Guid.CreateVersion7(), new { reference = Guid.NewGuid() });

        await api.ReportAsync("transfer.executed", transfer, id);
        var response = await api.ReportAsync("transfer.executed", transfer, id);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        (await CountReportsAsync()).ShouldBe(before + 1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"id": "1"}""")]
    [InlineData("""{"type": "transfer.executed", "occurredAt": "2026-01-15T09:30:00Z", "data": {}}""")]
    public async Task What_cannot_be_read_is_refused_even_if_the_bank_has_signed_it(string body)
    {
        var before = await CountReportsAsync();

        var response = await api.SendReportAsync(body);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CountReportsAsync()).ShouldBe(before);
    }

    /// <summary>If the answer were no, the bank would send it again and again.</summary>
    [Fact]
    public async Task What_is_of_no_interest_is_accepted_and_forgotten()
    {
        var before = await CountReportsAsync();

        var response = await api.ReportAsync("account.fee-charged", new { amount = 1 });

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        (await CountReportsAsync()).ShouldBe(before);
    }

    private async Task<long> CountReportsAsync()
    {
        await using var scope = api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<DbSession>().QuerySingleAsync<long>(
            "SELECT count(*) FROM messaging.inbox WHERE name LIKE 'bank.%'", new { }, TestContext.Current.CancellationToken);
    }
}
