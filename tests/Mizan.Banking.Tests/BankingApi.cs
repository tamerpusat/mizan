using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Domain.Wallets;
using Mizan.Banking.Tests;
using Mizan.UseCases.Messaging;

[assembly: AssemblyFixture(typeof(PostgresServer))]
[assembly: AssemblyFixture(typeof(BrokerServer))]
[assembly: AssemblyFixture(typeof(TestIssuer))]
[assembly: AssemblyFixture(typeof(FakeBank))]

namespace Mizan.Banking.Tests;

/// <summary>The complete service between a ledger and a bank that do what a test wants.</summary>
public class BankingApi(PostgresServer postgres, BrokerServer rabbit, TestIssuer issuer, FakeBank bank)
    : ServiceUnderTest<Program>("banking", postgres, rabbit, issuer)
{
    private const string Secret = "secret of the tests";

    /// <summary>From this the bank knows who asks. Several services are tested at the same time.</summary>
    public string BankKey { get; } = $"key {Guid.NewGuid():N}";

    /// <summary>What the ledger is asked to book.</summary>
    public Listener Ledger => field ??= new Listener(Broker, "ledger");

    /// <summary>After this time it asks the bank for an outcome that the bank has not reported.</summary>
    protected virtual TimeSpan AskAgainAfter => TimeSpan.FromMinutes(1);

    /// <summary>How long it waits for an answer.</summary>
    protected virtual TimeSpan Patience => TimeSpan.FromSeconds(10);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>An account that no other test uses. Whether its check digits are right is not checked here.</summary>
    public static string NewIban() => $"TR{RandomNumberGenerator.GetString("0123456789", 24)}";

    /// <returns>The id of the withdrawal.</returns>
    public async Task<Guid> HearAboutWithdrawalAsync(string iban, string? traceParent = null)
    {
        var id = Guid.CreateVersion7();
        await Broker.DeliverAsync(
            "banking",
            MessageNameAttribute.Of(typeof(WithdrawalRequested)),
            JsonSerializer.Serialize(
                new WithdrawalRequested(id, 60, "TRY", new Payee("Ayşe Yılmaz"), iban), JsonSerializerOptions.Web),
            DateTimeOffset.UtcNow,
            traceParent);
        return id;
    }

    /// <summary>The ledger tells about a wallet, and this waits until the news has arrived.</summary>
    public async Task<TestWallet> HearAboutWalletAsync(string currency = "TRY")
    {
        var wallet = new TestWallet(Guid.NewGuid(), Guid.NewGuid());
        await HearNewsAsync<WalletOpened>(wallet, DateTimeOffset.UtcNow, currency);
        await WaitUntilKnownAsync(wallet, isFrozen: false);
        return wallet;
    }

    /// <typeparam name="T">What has happened to it.</typeparam>
    internal Task HearNewsAsync<T>(TestWallet wallet, DateTimeOffset occurredAt, string currency = "TRY") => ReceiveAsync(
        MessageNameAttribute.Of(typeof(T)),
        $$"""{ "wallet": { "walletId": "{{wallet.Id}}", "ownerId": "{{wallet.OwnerId}}" }, "currency": "{{currency}}" }""",
        occurredAt);

    public Task WaitUntilKnownAsync(TestWallet wallet, bool isFrozen) => Eventually.GetAsync(
        async () =>
        {
            await using var scope = Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IWalletDirectory>().FindAsync(wallet.Id, Cancellation);
        },
        known => known?.IsFrozen == isFrozen);

    public Task<HttpResponseMessage> StartTopUpAsync(TestWallet wallet, decimal amount, Guid? customer = null) =>
        CreateClientFor(customer ?? wallet.OwnerId).PostAsJsonAsync(
            "/api/v1/top-ups", new { walletId = wallet.Id, amount }, Cancellation);

    /// <summary>What the bank reports on its own.</summary>
    public Task<HttpResponseMessage> ReportAsync(string type, object data, Guid? id = null, string secret = Secret) =>
        SendReportAsync(
            JsonSerializer.Serialize(
                new { id = id ?? Guid.CreateVersion7(), type, occurredAt = DateTimeOffset.UtcNow, data },
                JsonSerializerOptions.Web),
            secret);

    public async Task<HttpResponseMessage> SendReportAsync(string body, string secret = Secret)
    {
        var time = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{time}.{body}"));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/bank")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Bank-Signature", $"t={time},v1={Convert.ToHexStringLower(signature)}");
        return await CreateClient().SendAsync(request, Cancellation);
    }

    internal Task<CompleteWithdrawal> HearThatItIsPaidOutAsync(Guid withdrawal) =>
        Ledger.HearAsync<CompleteWithdrawal>(command => command.TransactionId == withdrawal);

    internal Task<ReturnWithdrawal> HearThatItIsReturnedAsync(Guid withdrawal) =>
        Ledger.HearAsync<ReturnWithdrawal>(command => command.TransactionId == withdrawal);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Bank:Address", bank.Address);
        builder.UseSetting("Bank:ApiKey", BankKey);
        builder.UseSetting("Bank:PaymentPage", "https://bank.test/pay");
        builder.UseSetting("Bank:ReturnTo", "https://mizan.test/");
        builder.UseSetting("Bank:Secret", Secret);
        builder.UseSetting("Bank:AskAgainAfter", AskAgainAfter.ToString());
        builder.UseSetting("Bank:Patience", Patience.ToString());
    }
}

/// <summary>A wallet in the ledger, as far as this service knows it.</summary>
public sealed record TestWallet(Guid Id, Guid OwnerId);

/// <summary>Does not wait for long, neither for an answer nor for a report.</summary>
public sealed class ImpatientBankingApi(PostgresServer postgres, BrokerServer rabbit, TestIssuer issuer, FakeBank bank)
    : BankingApi(postgres, rabbit, issuer, bank)
{
    protected override TimeSpan AskAgainAfter => TimeSpan.FromSeconds(1);

    protected override TimeSpan Patience => TimeSpan.FromSeconds(1);
}
