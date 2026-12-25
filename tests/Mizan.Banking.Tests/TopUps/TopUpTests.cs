using System.Net.Http.Json;
using System.Text.Json;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Application.TopUps.GetTopUp;
using Mizan.Banking.Application.TopUps.StartTopUp;
using static Mizan.Testing.Contract;

namespace Mizan.Banking.Tests.TopUps;

/// <summary>From the wish of a customer to add money to the order that the ledger gets.</summary>
public sealed class TopUpTests(BankingApi api) : IClassFixture<BankingApi>
{
    private readonly Contract _contract = new(receiver: "banking", sender: "ledger");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Whoever_has_a_new_wallet_can_add_money_to_it()
    {
        var wallet = new TestWallet(
            new("a5e00000-0000-4000-8000-000000000001"), new("a5e00000-0000-4000-8000-000000000009"));

        await _contract.NeedsAsync(
            "a new wallet",
            "ledger.events.wallet-opened.v1",
            new { currency = Currency("EUR"), wallet = new { walletId = Id(wallet.Id), ownerId = Id(wallet.OwnerId) } },
            api.ReceiveAsync);
        await api.WaitUntilKnownAsync(wallet, isFrozen: false);

        var started = await StartAsync(wallet, 250.75m);
        started.PaymentPage.ShouldStartWith("https://bank.test/pay?");
        (await GetAsync(wallet, started.Id)).ShouldBe(new TopUpOverview(started.Id, wallet.Id, 250.75m, "EUR", "Started"));
    }

    [Fact]
    public async Task Money_that_a_customer_has_paid_is_booked_in_the_ledger()
    {
        var wallet = await api.HearAboutWalletAsync();
        var started = await StartAsync(wallet, 250.75m);

        await api.ReportAsync("payment.succeeded", new { reference = started.Id });

        await api.Ledger.HearAsync<DepositMoney>(
            command => command == new DepositMoney(started.Id, wallet.Id, 250.75m, "TRY"));
        (await GetAsync(wallet, started.Id)).Status.ShouldBe("Paid");
    }

    [Fact]
    public async Task However_often_the_bank_says_it_the_money_is_booked_once()
    {
        var wallet = await api.HearAboutWalletAsync();
        var started = await StartAsync(wallet, 10);
        var report = Guid.CreateVersion7();

        await api.ReportAsync("payment.succeeded", new { reference = started.Id }, report);
        await api.ReportAsync("payment.succeeded", new { reference = started.Id }, report);
        await api.ReportAsync("payment.succeeded", new { reference = started.Id });

        await api.Ledger.HearAsync<DepositMoney>(command => command.TopUpId == started.Id);
        await PayAsync(await StartAsync(wallet, 1));
        (await api.Broker.TakeAllAsync("ledger")).ShouldBeEmpty();
    }

    [Fact]
    public async Task If_the_customer_changes_their_mind_nothing_is_booked()
    {
        var wallet = await api.HearAboutWalletAsync();
        var started = await StartAsync(wallet, 10);

        await api.ReportAsync("payment.failed", new { reference = started.Id, reason = "DS02" });

        await Eventually.GetAsync(() => GetAsync(wallet, started.Id), topUp => topUp.Status == "NotPaid");
        await PayAsync(await StartAsync(wallet, 1));
        (await api.Broker.TakeAllAsync("ledger")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Nobody_can_ask_for_money_in_the_name_of_somebody_else()
    {
        var wallet = await api.HearAboutWalletAsync();
        var started = await StartAsync(wallet, 10);
        var stranger = Guid.NewGuid();

        await (await api.StartTopUpAsync(wallet, 10, stranger)).ShouldBeRefusedAsync(HttpStatusCode.NotFound, "Wallet.NotFound");
        var response = await api.CreateClientFor(stranger).GetAsync($"/api/v1/top-ups/{started.Id}", Cancellation);
        await response.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "TopUp.NotFound");
    }

    [Fact]
    public async Task A_wallet_that_nobody_knows_is_refused()
    {
        var unknown = new TestWallet(Guid.NewGuid(), Guid.NewGuid());

        await (await api.StartTopUpAsync(unknown, 10)).ShouldBeRefusedAsync(HttpStatusCode.NotFound, "Wallet.NotFound");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(0.001)]
    [InlineData(1_000_000.01)]
    public async Task An_amount_that_makes_no_sense_is_refused(decimal amount)
    {
        var wallet = await api.HearAboutWalletAsync();

        await (await api.StartTopUpAsync(wallet, amount)).ShouldBeRefusedAsync(HttpStatusCode.BadRequest, "Validation.Failed");
    }

    /// <summary>What counts is what happened last, and not what is heard last.</summary>
    [Fact]
    public async Task A_frozen_wallet_takes_no_money_until_it_can_be_used_again()
    {
        var wallet = new TestWallet(
            new("f402e000-0000-4000-8000-000000000001"), new("f402e000-0000-4000-8000-000000000009"));
        var opened = DateTimeOffset.UtcNow.AddMinutes(-10);

        await _contract.NeedsAsync(
            "a wallet that is frozen",
            "ledger.events.wallet-frozen.v1",
            NewsAbout(wallet),
            (name, body) => api.ReceiveAsync(name, body, opened.AddMinutes(1)));
        await api.WaitUntilKnownAsync(wallet, isFrozen: true);
        await api.HearNewsAsync<WalletOpened>(wallet, opened);
        await api.HearAboutWalletAsync();
        await (await api.StartTopUpAsync(wallet, 10)).ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.Frozen");

        await _contract.NeedsAsync(
            "a wallet that is unfrozen",
            "ledger.events.wallet-unfrozen.v1",
            NewsAbout(wallet),
            (name, body) => api.ReceiveAsync(name, body, opened.AddMinutes(2)));
        await api.WaitUntilKnownAsync(wallet, isFrozen: false);
        await StartAsync(wallet, 10);
    }

    private static object NewsAbout(TestWallet wallet) =>
        new { currency = Currency("TRY"), wallet = new { walletId = Id(wallet.Id), ownerId = Id(wallet.OwnerId) } };

    private async Task<StartedTopUp> StartAsync(TestWallet wallet, decimal amount)
    {
        var response = await api.StartTopUpAsync(wallet, amount);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<StartedTopUp>(JsonSerializerOptions.Web, Cancellation))!;
    }

    private async Task PayAsync(StartedTopUp topUp)
    {
        await api.ReportAsync("payment.succeeded", new { reference = topUp.Id });
        await api.Ledger.HearAsync<DepositMoney>(command => command.TopUpId == topUp.Id);
    }

    private async Task<TopUpOverview> GetAsync(TestWallet wallet, Guid id) =>
        (await api.CreateClientFor(wallet.OwnerId).GetFromJsonAsync<TopUpOverview>($"/api/v1/top-ups/{id}", Cancellation))!;
}
