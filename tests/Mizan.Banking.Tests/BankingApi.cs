using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Mizan.Banking.Application.Messages;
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
                new WithdrawalRequested(id, 60, "TRY", new WalletInMessage("Ayşe Yılmaz"), iban), JsonSerializerOptions.Web),
            DateTimeOffset.UtcNow,
            traceParent);
        return id;
    }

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
        builder.UseSetting("Bank:ApiKey", FakeBank.ApiKey);
        builder.UseSetting("Bank:WebhookSecret", Secret);
        builder.UseSetting("Bank:AskAgainAfter", AskAgainAfter.ToString());
        builder.UseSetting("Bank:Patience", Patience.ToString());
    }
}

/// <summary>Does not wait for long, neither for an answer nor for a report.</summary>
public sealed class ImpatientBankingApi(PostgresServer postgres, BrokerServer rabbit, TestIssuer issuer, FakeBank bank)
    : BankingApi(postgres, rabbit, issuer, bank)
{
    protected override TimeSpan AskAgainAfter => TimeSpan.FromSeconds(1);

    protected override TimeSpan Patience => TimeSpan.FromSeconds(1);
}
