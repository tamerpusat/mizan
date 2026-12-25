using System.Net.Http.Json;
using Mizan.Ledger.Application.Wallets;
using Mizan.Ledger.Application.Wallets.GetStatement;

namespace Mizan.Ledger.IntegrationTests.Infrastructure;

/// <summary>A signed-in customer. Everything they do goes through the public HTTP API.</summary>
public sealed record Customer(HttpClient Client, Guid WalletId, string WalletNumber, string Name)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public Task<HttpResponseMessage> DepositAsync(decimal amount, string? idempotencyKey = null) =>
        PostAsync($"/api/v1/wallets/{WalletId}/deposits", new { Amount = amount }, idempotencyKey);

    public Task<HttpResponseMessage> WithdrawAsync(
        decimal amount, string iban = "TR33 0006 1005 1978 6457 8413 26", string? idempotencyKey = null) =>
        PostAsync($"/api/v1/wallets/{WalletId}/withdrawals", new { Amount = amount, Iban = iban }, idempotencyKey);

    public Task<HttpResponseMessage> TransferAsync(
        Customer recipient, decimal amount, string? idempotencyKey = null, string? description = null) =>
        TransferAsync(recipient.WalletNumber, amount, idempotencyKey, description);

    public Task<HttpResponseMessage> TransferAsync(
        string walletNumber, decimal amount, string? idempotencyKey = null, string? description = null) =>
        PostAsync(
            "/api/v1/transfers",
            new
            {
                SourceWalletId = WalletId,
                DestinationWalletNumber = walletNumber,
                Amount = amount,
                Description = description,
            },
            idempotencyKey);

    public async Task<decimal> GetBalanceAsync()
    {
        var wallets = await Client.GetFromJsonAsync<List<WalletSummary>>("/api/v1/wallets", Cancellation);
        return wallets!.Single(wallet => wallet.Id == WalletId).Balance;
    }

    public async Task<Statement> GetStatementAsync(int limit = 100, long? before = null)
    {
        var cursor = before is null ? string.Empty : $"&before={before}";
        return (await Client.GetFromJsonAsync<Statement>(
            $"/api/v1/wallets/{WalletId}/statement?limit={limit}{cursor}", Cancellation))!;
    }

    private async Task<HttpResponseMessage> PostAsync(string url, object body, string? idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", idempotencyKey ?? Guid.NewGuid().ToString());
        return await Client.SendAsync(request, Cancellation);
    }
}
