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
        await PostAsync($"transactions/{transfer.TransactionId}/reversal", new { Reason = "A mistake" });
        var deposit = await api.DepositAsync(baris, 25.50m);
        await FollowAsync<RecordStatementMessage>(
            new { Currency = "TRY", Until = DateTimeOffset.UtcNow, LinesInAll = 0, Lines = Array.Empty<object>() });
        await TakeBackAsync(deposit);
        var paidOut = await (await ayse.WithdrawAsync(20)).ReadReceiptAsync();
        await FollowAsync<CompleteWithdrawalMessage>(new { paidOut.TransactionId });
        var returned = await (await ayse.WithdrawAsync(30)).ReadReceiptAsync();
        await FollowAsync<ReturnWithdrawalMessage>(new { returned.TransactionId, Reason = "AccountClosed" });
        await PostAsync($"wallets/{baris.WalletNumber}/freeze");
        await PostAsync($"wallets/{baris.WalletNumber}/unfreeze");

        Contract.ShouldBeKeptBy("ledger", new Dictionary<string, ReceivedMessage>
        {
            ["a deposit"] = await HearAsync<MoneyDepositedMessage>(message => message.TransactionId == deposit),
            ["a deposit that is taken back"] = await HearAsync<DepositTakenBackMessage>(_ => true),
            ["a transfer"] = await HearAsync<MoneyTransferredMessage>(_ => true),
            ["a transfer that is reversed"] = await HearAsync<TransactionReversedMessage>(_ => true),
            ["a withdrawal"] = await api.Banking.HearAsWrittenAsync<WithdrawalRequestedMessage>(_ => true),
            ["a withdrawal that was paid out"] = await HearAsync<WithdrawalCompletedMessage>(_ => true),
            ["a withdrawal that could not be paid out"] = await HearAsync<WithdrawalReturnedMessage>(_ => true),
            ["a new wallet"] = await api.Banking.HearAsWrittenAsync<WalletOpenedMessage>(_ => true),
            ["a wallet that is frozen"] = await HearAsync<WalletFrozenMessage>(_ => true),
            ["a wallet that is unfrozen"] = await HearAsync<WalletUnfrozenMessage>(_ => true),
        });

        Task<ReceivedMessage> HearAsync<T>(Func<T, bool> matches) => api.Listener.HearAsWrittenAsync(matches);

        Task FollowAsync<T>(object message) => api.ReceiveAsync(
            MessageNameAttribute.Of(typeof(T)),
            JsonSerializer.Serialize(message, JsonSerializerOptions.Web),
            DateTimeOffset.UtcNow);

        // As soon as the ledger has heard from the bank that the money is not there.
        Task TakeBackAsync(Guid deposit) => Eventually.GetAsync(
            () => backOffice.PostAsJsonAsync(
                $"/api/v1/operations/transactions/{deposit}/reversal",
                new { Reason = "It has never come" },
                TestContext.Current.CancellationToken),
            response => response.IsSuccessStatusCode);

        async Task PostAsync(string url, object? body = null) => (await backOffice.PostAsJsonAsync(
            $"/api/v1/operations/{url}", body, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
    }
}
