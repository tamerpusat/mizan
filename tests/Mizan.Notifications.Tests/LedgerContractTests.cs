using Mizan.Notifications.Application.GetNotifications;
using Mizan.Notifications.Application.Messages;
using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;
using static Mizan.Testing.Contract;

namespace Mizan.Notifications.Tests;

/// <summary>
/// What this service needs to hear from the ledger, and whom it tells what. The messages take the whole way: from the
/// broker through the inbox and the database to the customer.
/// </summary>
public sealed class LedgerContractTests(NotificationsApi api) : IClassFixture<NotificationsApi>
{
    private static readonly Guid Ayse = new("a5e00000-0000-4000-8000-000000000001");
    private static readonly Guid Baris = new("ba415000-0000-4000-8000-000000000002");
    private static readonly DateTimeOffset Occurrence = new(2026, 1, 15, 9, 30, 0, TimeSpan.Zero);

    private readonly Contract _contract = new(receiver: "notifications", sender: "ledger");

    [Fact]
    public async Task A_deposit_is_told_to_the_owner_of_the_wallet()
    {
        await ReceiveAsync<MoneyDeposited>("a deposit", new
        {
            amount = Amount(250.75m),
            currency = Currency("TRY"),
            to = new { ownerId = Id(Ayse) },
        });

        await ShouldBeToldAsync(Ayse, NotificationKind.MoneyAdded, 250.75m);
    }

    [Fact]
    public async Task A_transfer_is_told_to_the_recipient_with_the_name_of_the_sender()
    {
        await ReceiveAsync<MoneyTransferred>("a transfer", new
        {
            amount = Amount(120),
            currency = Currency("TRY"),
            from = new { ownerName = Text("Ayşe Yılmaz") },
            to = new { ownerId = Id(Baris) },
        });

        await ShouldBeToldAsync(Baris, NotificationKind.MoneyReceived, 120, counterparty: "Ayşe Yılmaz");
    }

    [Fact]
    public async Task A_transfer_that_is_reversed_is_told_to_both()
    {
        await ReceiveAsync<TransactionReversed>("a transfer that is reversed", new
        {
            amount = Amount(60),
            currency = Currency("TRY"),
            from = new { ownerId = Id(Baris) },
            to = new { ownerId = Id(Ayse) },
        });

        await ShouldBeToldAsync(Baris, NotificationKind.MoneyTakenBack, 60);
        await ShouldBeToldAsync(Ayse, NotificationKind.MoneyReturned, 60);
    }

    [Fact]
    public async Task A_deposit_that_is_reversed_is_told_to_the_owner_of_the_wallet()
    {
        await ReceiveAsync<TransactionReversed>("a deposit that is reversed", new
        {
            amount = Amount(30),
            currency = Currency("TRY"),
            from = new { ownerId = Id(Ayse) },
            to = PactNet.Matchers.Match.Null(),
        });

        await ShouldBeToldAsync(Ayse, NotificationKind.MoneyTakenBack, 30);
    }

    [Fact]
    public async Task A_withdrawal_that_was_paid_out_is_told_to_whoever_asked_for_it()
    {
        await ReceiveAsync<WithdrawalCompleted>("a withdrawal that was paid out", new
        {
            amount = Amount(75),
            currency = Currency("TRY"),
            from = new { ownerId = Id(Ayse) },
        });

        await ShouldBeToldAsync(Ayse, NotificationKind.MoneyPaidOut, 75);
    }

    [Fact]
    public async Task A_withdrawal_that_could_not_be_paid_out_is_told_with_the_reason()
    {
        await ReceiveAsync<WithdrawalReturned>("a withdrawal that could not be paid out", new
        {
            amount = Amount(80),
            currency = Currency("TRY"),
            from = new { ownerId = Id(Ayse) },
            reason = Text("AccountClosed"),
        });

        await ShouldBeToldAsync(Ayse, NotificationKind.MoneyNotPaidOut, 80, reason: "AccountClosed");
    }

    [Fact]
    public async Task A_wallet_that_is_frozen_is_told_to_its_owner()
    {
        await ReceiveAsync<WalletFrozen>("a wallet that is frozen", new
        {
            currency = Currency("TRY"),
            wallet = new { ownerId = Id(Ayse) },
        });

        await ShouldBeToldAsync(Ayse, NotificationKind.WalletFrozen, amount: null);
    }

    [Fact]
    public async Task A_wallet_that_is_unfrozen_is_told_to_its_owner()
    {
        await ReceiveAsync<WalletUnfrozen>("a wallet that is unfrozen", new
        {
            currency = Currency("TRY"),
            wallet = new { ownerId = Id(Ayse) },
        });

        await ShouldBeToldAsync(Ayse, NotificationKind.WalletUnfrozen, amount: null);
    }

    private Task ReceiveAsync<T>(string occasion, object content) =>
        _contract.NeedsAsync(
            occasion, MessageNameAttribute.Of(typeof(T)), content, (name, body) => api.ReceiveAsync(name, body, Occurrence));

    private async Task ShouldBeToldAsync(
        Guid userId, NotificationKind kind, decimal? amount, string? counterparty = null, string? reason = null)
    {
        var notifications = await Eventually.GetAsync(
            () => api.GetNotificationsAsync(userId), items => items.Any(IsMeant));

        var notification = notifications.Single(IsMeant);
        notification.Counterparty.ShouldBe(counterparty);
        notification.Reason.ShouldBe(reason);
        notification.CreatedAt.ShouldBe(Occurrence);

        bool IsMeant(NotificationItem item) =>
            (item.Kind, item.Amount, item.Currency) == (kind.ToString(), amount, "TRY");
    }
}
