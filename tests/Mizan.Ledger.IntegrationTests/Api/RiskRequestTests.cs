using System.Net.Http.Json;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Mizan.UseCases.Messaging;
using static Mizan.Testing.Contract;

namespace Mizan.Ledger.IntegrationTests.Api;

/// <summary>What the ledger does when the risk service asks it to, and what it needs to know for that.</summary>
public sealed class RiskRequestTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    private static readonly Guid Wallet = new("ca700000-0000-4000-8000-000000000003");
    private static readonly Guid Case = new("ca5e0000-0000-4000-8000-000000000005");

    private readonly Contract _contract = new(receiver: "ledger", sender: "risk");

    [Fact]
    public async Task A_wallet_is_frozen_until_the_case_turns_out_to_be_none()
    {
        var can = await api.NewCustomerAsync(balance: 100);
        var elif = await api.NewCustomerAsync();

        await FollowAsync<FreezeWalletMessage>("a wallet that has to be frozen", can);
        await api.Listener.HearAsync<WalletFrozenMessage>(message => message.Wallet.WalletId == can.WalletId);
        await (await can.TransferAsync(elif, 10)).ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.Frozen");

        await FollowAsync<UnfreezeWalletMessage>("a wallet that can be used again", can);
        await api.Listener.HearAsync<WalletUnfrozenMessage>(message => message.Wallet.WalletId == can.WalletId);
        (await can.TransferAsync(elif, 10)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task What_an_operator_has_frozen_stays_frozen()
    {
        var can = await api.NewCustomerAsync(balance: 100);
        var backOffice = await api.SignInAsOperatorAsync();
        (await backOffice.PostAsJsonAsync<object?>(
            $"/api/v1/operations/wallets/{can.WalletNumber}/freeze", null, TestContext.Current.CancellationToken))
            .EnsureSuccessStatusCode();

        var suspicion = Guid.NewGuid();
        await RequestAsync<FreezeWalletMessage>(can, suspicion);
        await RequestAsync<UnfreezeWalletMessage>(can, suspicion);

        await WaitUntilAllIsDoneAsync();
        await (await can.TransferAsync(await api.NewCustomerAsync(), 10))
            .ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.Frozen");
    }

    [Fact]
    public async Task A_request_that_was_overtaken_comes_too_late()
    {
        var can = await api.NewCustomerAsync(balance: 100);
        var suspicion = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await RequestAsync<UnfreezeWalletMessage>(can, suspicion, now);
        await WaitUntilAllIsDoneAsync();
        await RequestAsync<FreezeWalletMessage>(can, suspicion, now.AddMinutes(-1));

        await WaitUntilAllIsDoneAsync();
        (await can.TransferAsync(await api.NewCustomerAsync(), 10)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    /// <summary>They are done one after the other. When another wallet has reacted, all earlier ones have had their chance.</summary>
    private async Task WaitUntilAllIsDoneAsync()
    {
        var witness = await api.NewCustomerAsync();
        await RequestAsync<FreezeWalletMessage>(witness, Guid.NewGuid());
        await api.Listener.HearAsync<WalletFrozenMessage>(message => message.Wallet.WalletId == witness.WalletId);
    }

    /// <summary>In the contract, the wallet always has the same id. Here it gets the one of a wallet that exists.</summary>
    private Task FollowAsync<T>(string occasion, Customer customer) => _contract.NeedsAsync(
        occasion,
        MessageNameAttribute.Of(typeof(T)),
        new { walletId = Id(Wallet), caseId = Id(Case) },
        (name, body) => api.ReceiveAsync(
            name, body.Replace($"{Wallet}", $"{customer.WalletId}", StringComparison.Ordinal), DateTimeOffset.UtcNow));

    private Task RequestAsync<T>(Customer customer, Guid caseId, DateTimeOffset? madeAt = null) => api.ReceiveAsync(
        MessageNameAttribute.Of(typeof(T)),
        $$"""{ "walletId": "{{customer.WalletId}}", "caseId": "{{caseId}}" }""",
        madeAt ?? DateTimeOffset.UtcNow);
}
