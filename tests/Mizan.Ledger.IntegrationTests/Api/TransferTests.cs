using System.Net.Http.Json;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.IntegrationTests.Infrastructure;

namespace Mizan.Ledger.IntegrationTests.Api;

public sealed class TransferTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_transfer_shows_up_on_both_statements()
    {
        var ayse = await api.NewCustomerAsync(balance: 1_000, name: "Ayşe Yılmaz");
        var baris = await api.NewCustomerAsync(name: "Barış Demir");

        var receipt = await (await ayse.TransferAsync(baris, 250.75m, description: "Kira")).ReadReceiptAsync();

        var sent = (await ayse.GetStatementAsync()).Lines[0];
        sent.TransactionId.ShouldBe(receipt.TransactionId);
        sent.Amount.ShouldBe(-250.75m);
        sent.BalanceAfter.ShouldBe(749.25m);
        sent.Counterparty.ShouldBe("Barış Demir");
        sent.Description.ShouldBe("Kira");

        var received = (await baris.GetStatementAsync()).Lines.ShouldHaveSingleItem();
        received.TransactionId.ShouldBe(receipt.TransactionId);
        received.Amount.ShouldBe(250.75m);
        received.BalanceAfter.ShouldBe(250.75m);
        received.Counterparty.ShouldBe("Ayşe Yılmaz");
    }

    [Fact]
    public async Task The_other_services_hear_about_a_transfer_shortly_afterwards()
    {
        var ayse = await api.NewCustomerAsync(balance: 1_000, name: "Ayşe Yılmaz");
        var baris = await api.NewCustomerAsync(name: "Barış Demir");

        var receipt = await (await ayse.TransferAsync(baris, 250.75m)).ReadReceiptAsync();

        var transfer = await api.Listener.HearAsync<MoneyTransferredMessage>(about => about.To.WalletId == baris.WalletId);
        (transfer.TransactionId, transfer.Amount, transfer.Currency).ShouldBe((receipt.TransactionId, 250.75m, "TRY"));
        (transfer.From.WalletNumber, transfer.From.OwnerName).ShouldBe((ayse.WalletNumber, "Ayşe Yılmaz"));
        (transfer.To.WalletNumber, transfer.To.OwnerName).ShouldBe((baris.WalletNumber, "Barış Demir"));
    }

    [Fact]
    public async Task A_refused_transfer_changes_nothing_and_nobody_hears_of_it()
    {
        var sender = await api.NewCustomerAsync(balance: 10);
        var recipient = await api.NewCustomerAsync();

        var refused = await sender.TransferAsync(recipient, 10.01m);
        await refused.ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.InsufficientFunds");

        // Hears of the first transfer to this wallet, so it would be the refused one if there were a message about it.
        await sender.TransferAsync(recipient, 1);
        var transfer = await api.Listener.HearAsync<MoneyTransferredMessage>(about => about.To.WalletId == recipient.WalletId);
        transfer.Amount.ShouldBe(1);
        (await sender.GetBalanceAsync()).ShouldBe(9);
        (await recipient.GetStatementAsync()).Lines.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_refused_key_can_be_used_again_once_the_cause_is_gone()
    {
        var sender = await api.NewCustomerAsync(balance: 10);
        var recipient = await api.NewCustomerAsync();
        var key = Guid.NewGuid().ToString();
        var refused = await sender.TransferAsync(recipient, 50, key);
        await refused.ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.InsufficientFunds");

        await api.DepositAsync(sender, 90);
        var retried = await sender.TransferAsync(recipient, 50, key);

        retried.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await recipient.GetBalanceAsync()).ShouldBe(50);
    }

    [Fact]
    public async Task A_key_cannot_be_reused_for_another_payment()
    {
        var sender = await api.NewCustomerAsync(balance: 100);
        var recipient = await api.NewCustomerAsync();
        var key = Guid.NewGuid().ToString();
        await sender.TransferAsync(recipient, 10, key);

        var response = await sender.TransferAsync(recipient, 20, key);

        await response.ShouldBeRefusedAsync(HttpStatusCode.Conflict, "Idempotency.KeyReused");
    }

    [Fact]
    public async Task Two_customers_can_happen_to_use_the_same_key()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var baris = await api.NewCustomerAsync(balance: 100);

        (await ayse.TransferAsync(baris, 10, "same-key")).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await baris.TransferAsync(ayse, 10, "same-key")).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Nobody_can_spend_from_someone_elses_wallet()
    {
        var victim = await api.NewCustomerAsync(balance: 100);
        var thief = await api.NewCustomerAsync();

        var response = await (thief with { WalletId = victim.WalletId }).TransferAsync(thief.WalletNumber, 100);

        await response.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "Wallet.NotFound");
        (await victim.GetBalanceAsync()).ShouldBe(100);
    }

    [Fact]
    public async Task A_frozen_wallet_can_neither_send_nor_receive_until_it_is_unfrozen()
    {
        var customer = await api.NewCustomerAsync(balance: 100);
        var friend = await api.NewCustomerAsync(balance: 100);
        var backOffice = await api.SignInAsOperatorAsync();

        await backOffice.PostAsync($"/api/v1/operations/wallets/{customer.WalletNumber}/freeze", null, Cancellation);

        await (await customer.TransferAsync(friend, 1))
            .ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Wallet.Frozen");
        await (await friend.TransferAsync(customer, 1))
            .ShouldBeRefusedAsync(HttpStatusCode.UnprocessableEntity, "Transfer.RecipientCannotReceive");

        await backOffice.PostAsync($"/api/v1/operations/wallets/{customer.WalletNumber}/unfreeze", null, Cancellation);

        (await customer.TransferAsync(friend, 1)).StatusCode.ShouldBe(HttpStatusCode.Created);
        await api.Listener.HearAsync<WalletFrozenMessage>(about => about.Wallet.WalletId == customer.WalletId);
        await api.Listener.HearAsync<WalletUnfrozenMessage>(about => about.Wallet.WalletId == customer.WalletId);
    }

    [Fact]
    public async Task A_reversal_returns_the_money()
    {
        var sender = await api.NewCustomerAsync(balance: 100);
        var recipient = await api.NewCustomerAsync();
        var transfer = await (await sender.TransferAsync(recipient, 60)).ReadReceiptAsync();
        var backOffice = await api.SignInAsOperatorAsync();

        var reversal = await (await backOffice.PostAsJsonAsync(
            $"/api/v1/operations/transactions/{transfer.TransactionId}/reversal",
            new { Reason = "Sent by mistake" },
            Cancellation)).ReadReceiptAsync();

        reversal.Type.ShouldBe("Reversal");
        (await sender.GetBalanceAsync()).ShouldBe(100);
        (await recipient.GetBalanceAsync()).ShouldBe(0);

        // The original is still there: history is added to, never rewritten.
        (await recipient.GetStatementAsync()).Lines.Select(line => line.Amount).ShouldBe([-60m, 60m]);

        await api.Listener.HearAsync<TransactionReversedMessage>(about => about.OriginalTransactionId == transfer.TransactionId);
    }

    [Fact]
    public async Task Statement_pages_line_up_without_gaps_or_repeats()
    {
        var customer = await api.NewCustomerAsync();
        for (var i = 1; i <= 7; i++)
        {
            await api.DepositAsync(customer, i);
        }

        var amounts = new List<decimal>();
        long? cursor = null;
        do
        {
            var page = await customer.GetStatementAsync(limit: 3, before: cursor);
            amounts.AddRange(page.Lines.Select(line => line.Amount));
            cursor = page.NextCursor;

            // Something new arrives between two pages. With OFFSET this would repeat a line.
            await api.DepositAsync(customer, 100);
        }
        while (cursor is not null);

        amounts.ShouldBe([7, 6, 5, 4, 3, 2, 1]);
    }
}
