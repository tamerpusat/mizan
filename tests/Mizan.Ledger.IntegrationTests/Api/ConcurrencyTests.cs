using System.Net.Http.Json;
using Mizan.Ledger.Application.Operations.GetTrialBalance;
using Mizan.Ledger.IntegrationTests.Infrastructure;

namespace Mizan.Ledger.IntegrationTests.Api;

/// <summary>Many requests at the same moment, against the real database: the situations that lose money in practice.</summary>
public sealed class ConcurrencyTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_same_money_cannot_be_spent_twice()
    {
        var sender = await api.NewCustomerAsync(balance: 100);
        var recipient = await api.NewCustomerAsync();

        // Fifty attempts to send 10 from a wallet that holds 100: exactly ten can work.
        var responses = await Task.WhenAll(
            Enumerable.Range(0, 50).Select(_ => sender.TransferAsync(recipient, 10)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(10);
        foreach (var refused in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            await refused.ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.InsufficientFunds");
        }

        (await sender.GetBalanceAsync()).ShouldBe(0);
        (await recipient.GetBalanceAsync()).ShouldBe(100);
    }

    [Fact]
    public async Task Transfers_in_opposite_directions_do_not_deadlock()
    {
        var ayse = await api.NewCustomerAsync(balance: 1_000);
        var baris = await api.NewCustomerAsync(balance: 1_000);

        var responses = await Task.WhenAll(Enumerable.Range(0, 60).Select(i =>
            i % 2 == 0 ? ayse.TransferAsync(baris, 5) : baris.TransferAsync(ayse, 5)));

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.Created);
        (await ayse.GetBalanceAsync()).ShouldBe(1_000);
        (await baris.GetBalanceAsync()).ShouldBe(1_000);
    }

    [Fact]
    public async Task One_idempotency_key_pays_once_however_often_it_arrives()
    {
        var sender = await api.NewCustomerAsync(balance: 500);
        var recipient = await api.NewCustomerAsync();
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => sender.TransferAsync(recipient, 100, key)));

        var receipts = await Task.WhenAll(responses.Select(response => response.ReadReceiptAsync()));
        receipts.Distinct().Count().ShouldBe(1);
        (await sender.GetBalanceAsync()).ShouldBe(400);
        (await recipient.GetBalanceAsync()).ShouldBe(100);
    }

    [Fact]
    public async Task The_daily_limit_cannot_be_beaten_by_being_fast()
    {
        var sender = await api.NewCustomerAsync(balance: 100_000);
        var recipient = await api.NewCustomerAsync();

        // Each one alone is within the limit of 50,000; only two of them are together.
        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => sender.TransferAsync(recipient, 25_000)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(2);
        (await recipient.GetBalanceAsync()).ShouldBe(50_000);
    }

    [Fact]
    public async Task A_transaction_is_reversed_once_even_if_two_operators_click_together()
    {
        var sender = await api.NewCustomerAsync(balance: 100);
        var recipient = await api.NewCustomerAsync(balance: 100);
        var transfer = await (await sender.TransferAsync(recipient, 40)).ReadReceiptAsync();
        var backOffice = await api.SignInAsOperatorAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => backOffice.PostAsJsonAsync(
            $"/api/v1/operations/transactions/{transfer.TransactionId}/reversal",
            new { Reason = "Sent by mistake" },
            Cancellation)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).ShouldBe(7);
        (await sender.GetBalanceAsync()).ShouldBe(100);
        (await recipient.GetBalanceAsync()).ShouldBe(100);
    }

    [Fact]
    public async Task Opening_the_same_wallet_from_two_tabs_gives_one_wallet()
    {
        var customer = await api.NewCustomerAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            customer.Client.PostAsJsonAsync("/api/v1/wallets", new { Currency = "EUR" }, Cancellation)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).ShouldBe(7);
    }

    [Fact]
    public async Task Two_people_cannot_register_the_same_address_at_once()
    {
        var client = api.CreateClient();
        var registration = new { Email = $"{Guid.NewGuid():N}@mizan.test", FullName = "Twin", Password = "long enough" };

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            client.PostAsJsonAsync("/api/v1/auth/register", registration, Cancellation)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).ShouldBe(7);
    }

    [Fact]
    public async Task The_trial_balance_balances_even_while_money_is_moving()
    {
        var customers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => api.NewCustomerAsync(balance: 1_000)));
        var backOffice = await api.SignInAsOperatorAsync();

        var traffic = Parallel.ForEachAsync(
            Enumerable.Range(0, 300),
            new ParallelOptions { MaxDegreeOfParallelism = 15, CancellationToken = Cancellation },
            async (i, _) =>
            {
                var response = await customers[i % 6].TransferAsync(customers[(i + 1 + (i / 6 % 5)) % 6], 1 + (i % 7));
                response.StatusCode.ShouldBe(HttpStatusCode.Created);
            });

        var checks = 0;
        do
        {
            var report = await backOffice.GetFromJsonAsync<TrialBalance>(
                "/api/v1/operations/trial-balance", Cancellation);
            report!.Lines.ShouldAllBe(line => line.Difference == 0 && line.MismatchedWallets == 0);
            checks++;
        }
        while (!traffic.IsCompleted);

        checks.ShouldBeGreaterThan(1);
        await traffic;
    }
}
