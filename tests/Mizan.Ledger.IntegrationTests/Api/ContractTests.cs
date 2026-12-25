using System.Net.Http.Json;
using System.Text.Json;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.IntegrationTests.Api;

/// <summary>The other services have written down what they need to hear from the ledger. This is what it really says.</summary>
public sealed class ContractTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    [Fact]
    public async Task The_messages_have_everything_that_other_services_need()
    {
        var ayse = await api.NewCustomerAsync(balance: 100);
        var baris = await api.NewCustomerAsync();
        var backOffice = await api.SignInAsOperatorAsync();

        var transfer = await (await ayse.TransferAsync(baris, 60)).ReadReceiptAsync();
        await ReverseAsync(transfer.TransactionId);
        var deposit = await (await baris.DepositAsync(25.50m)).ReadReceiptAsync();
        await ReverseAsync(deposit.TransactionId);
        var paidOut = await (await ayse.WithdrawAsync(20)).ReadReceiptAsync();
        await FollowAsync<CompleteWithdrawalMessage>(new { paidOut.TransactionId });
        var returned = await (await ayse.WithdrawAsync(30)).ReadReceiptAsync();
        await FollowAsync<ReturnWithdrawalMessage>(new { returned.TransactionId, Reason = "AccountClosed" });
        await PostAsync($"wallets/{baris.WalletNumber}/freeze");
        await PostAsync($"wallets/{baris.WalletNumber}/unfreeze");

        Contract.ShouldBeKeptBy("ledger", new Dictionary<string, ReceivedMessage>
        {
            ["a deposit"] = await HearAsync<MoneyDepositedMessage>(message => message.TransactionId == deposit.TransactionId),
            ["a transfer"] = await HearAsync<MoneyTransferredMessage>(_ => true),
            ["a transfer that is reversed"] = await HearAsync<TransactionReversedMessage>(message => message.To is not null),
            ["a deposit that is reversed"] = await HearAsync<TransactionReversedMessage>(message => message.To is null),
            ["a withdrawal"] = await api.Banking.HearAsWrittenAsync<WithdrawalRequestedMessage>(_ => true),
            ["a withdrawal that was paid out"] = await HearAsync<WithdrawalCompletedMessage>(_ => true),
            ["a withdrawal that could not be paid out"] = await HearAsync<WithdrawalReturnedMessage>(_ => true),
            ["a wallet that is frozen"] = await HearAsync<WalletFrozenMessage>(_ => true),
            ["a wallet that is unfrozen"] = await HearAsync<WalletUnfrozenMessage>(_ => true),
        });

        Task<ReceivedMessage> HearAsync<T>(Func<T, bool> matches) => api.Listener.HearAsWrittenAsync(matches);

        Task FollowAsync<T>(object message) => api.ReceiveAsync(
            MessageNameAttribute.Of(typeof(T)),
            JsonSerializer.Serialize(message, JsonSerializerOptions.Web),
            DateTimeOffset.UtcNow);

        Task ReverseAsync(Guid transactionId) =>
            PostAsync($"transactions/{transactionId}/reversal", new { Reason = "A mistake" });

        async Task PostAsync(string url, object? body = null) => (await backOffice.PostAsJsonAsync(
            $"/api/v1/operations/{url}", body, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
    }
}
