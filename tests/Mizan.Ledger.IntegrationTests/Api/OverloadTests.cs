using Dapper;
using Microsoft.AspNetCore.Hosting;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Npgsql;

namespace Mizan.Ledger.IntegrationTests.Api;

public sealed class OverloadTests(OverloadTests.SmallApi api) : IClassFixture<OverloadTests.SmallApi>
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Whoever_comes_when_there_is_too_much_to_do_is_turned_away_at_once()
    {
        var sender = await api.NewCustomerAsync(balance: 100);
        var recipient = await api.NewCustomerAsync();
        await using var somebodyElse = new NpgsqlConnection(api.ConnectionString);
        await somebodyElse.OpenAsync(Cancellation);
        await using var transaction = await somebodyElse.BeginTransactionAsync(Cancellation);
        await somebodyElse.ExecuteAsync(
            "SELECT 1 FROM accounts WHERE id = @WalletId FOR UPDATE", new { sender.WalletId }, transaction);

        // The payment waits for the wallet and occupies the only place. One more request may wait, but not two.
        var payment = sender.TransferAsync(recipient, 10);
        await Eventually.GetAsync(
            () => somebodyElse.QuerySingleAsync<int>(
                "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'",
                transaction: transaction),
            waiting => waiting == 1);
        var others = new[] { AskForWalletsAsync(recipient), AskForWalletsAsync(recipient) };
        var turnedAway = await await Task.WhenAny(others).WaitAsync(Patience, Cancellation);

        turnedAway.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        turnedAway.Headers.RetryAfter.ShouldNotBeNull().Delta.ShouldBe(TimeSpan.FromSeconds(1));

        // Signing in has places of its own, and nobody is to think that the application is dead.
        await api.SignInAsOperatorAsync().WaitAsync(Patience, Cancellation);
        (await recipient.Client.GetAsync("/health/ready", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await transaction.RollbackAsync(Cancellation);
        (await payment).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await Task.WhenAll(others)).Select(response => response.StatusCode)
            .ShouldBe([HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable], ignoreOrder: true);
        (await AskForWalletsAsync(recipient)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> AskForWalletsAsync(Customer customer) =>
        customer.Client.GetAsync("/api/v1/wallets", Cancellation);

    /// <summary>Works on one request at a time and lets one more wait.</summary>
    public sealed class SmallApi(PostgresServer server, BrokerServer broker) : LedgerApi(server, broker)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Overload:RequestsAtOnce", "1");
            builder.UseSetting("Overload:RequestsWaiting", "1");
        }
    }
}
