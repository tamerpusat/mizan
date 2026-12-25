using System.Net.Http.Json;
using System.Text.Json;
using Mizan.Risk.Application.GetOpenCases;
using Mizan.Risk.Application.Messages;
using Mizan.UseCases.Messaging;

[assembly: AssemblyFixture(typeof(PostgresServer))]
[assembly: AssemblyFixture(typeof(BrokerServer))]
[assembly: AssemblyFixture(typeof(TestIssuer))]

namespace Mizan.Risk.Tests;

/// <summary>
/// The complete service with the thresholds of production: 10,000 lira are a lot, and 9,000 are almost as much.
/// </summary>
public sealed class RiskApi(PostgresServer postgres, BrokerServer rabbit, TestIssuer issuer)
    : ServiceUnderTest<Program>("risk", postgres, rabbit, issuer)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>What the ledger is asked to do.</summary>
    public Listener Ledger => field ??= new Listener(Broker, "ledger");

    internal Task HearAboutTransferAsync(WalletInMessage from, WalletInMessage to, decimal amount, DateTimeOffset occurredAt) =>
        ReceiveAsync(
            MessageNameAttribute.Of(typeof(MoneyTransferred)),
            JsonSerializer.Serialize(
                new MoneyTransferred(Guid.NewGuid(), amount, "TRY", from, to), JsonSerializerOptions.Web),
            occurredAt);

    /// <summary>The money goes to an account at a bank.</summary>
    internal Task HearAboutWithdrawalAsync(WalletInMessage from, decimal amount, DateTimeOffset occurredAt) =>
        ReceiveAsync(
            MessageNameAttribute.Of(typeof(WithdrawalRequested)),
            JsonSerializer.Serialize(
                new WithdrawalRequested(Guid.NewGuid(), amount, "TRY", from), JsonSerializerOptions.Web),
            occurredAt);

    internal async Task<IReadOnlyList<CaseOverview>> GetCasesAsync(WalletInMessage wallet)
    {
        var cases = await CreateClientFor(Guid.NewGuid(), "Operator")
            .GetFromJsonAsync<List<CaseOverview>>("/api/v1/risk/cases", Cancellation);
        return [.. cases!.Where(suspicion => suspicion.WalletNumber == wallet.WalletNumber)];
    }

    internal async Task<CaseOverview> WaitForCaseAsync(WalletInMessage wallet, Func<CaseOverview, bool>? matches = null) =>
        (await Eventually.GetAsync(
            () => GetCasesAsync(wallet), cases => cases.Any(suspicion => matches?.Invoke(suspicion) ?? true)))
        .ShouldHaveSingleItem();

    /// <summary>Another wallet that is suspicious for certain shows that everything before it has been looked at.</summary>
    internal async Task ShouldNotBeSuspiciousAsync(WalletInMessage wallet)
    {
        var now = DateTimeOffset.UtcNow;
        var witness = NewWallet();
        await HearAboutTransferAsync(NewWallet(), witness, 20_000, now);
        await HearAboutTransferAsync(witness, NewWallet(), 20_000, now);
        await WaitForCaseAsync(witness);

        (await GetCasesAsync(wallet)).ShouldBeEmpty();
    }

    /// <param name="caseId">The case.</param>
    /// <param name="decision">"confirm" or "dismiss".</param>
    internal Task<HttpResponseMessage> DecideAsync(Guid caseId, string decision) =>
        CreateClientFor(Guid.NewGuid(), "Operator").PostAsync($"/api/v1/risk/cases/{caseId}/{decision}", content: null, Cancellation);

    internal static WalletInMessage NewWallet(string owner = "Test Customer")
    {
        var id = Guid.NewGuid();
        return new WalletInMessage(id, $"MZ-{id:N}", owner);
    }
}
