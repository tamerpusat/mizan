using System.Net.Http.Json;
using Mizan.Ledger.Application.Operations.GetRecentTransactions;
using Mizan.Ledger.Application.Operations.GetTrialBalance;
using Mizan.Ledger.Domain.Wallets;
using Mizan.Ledger.IntegrationTests.Infrastructure;

namespace Mizan.Ledger.IntegrationTests.Api;

public sealed class BackOfficeTests(LedgerApi api) : IClassFixture<LedgerApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_trial_balance_lists_the_currencies_in_the_same_order_whatever_the_figures_are()
    {
        var customer = await api.NewCustomerAsync(balance: 100);
        await customer.Client.PostAsJsonAsync("/api/v1/wallets", new { Currency = "USD" }, Cancellation);
        var backOffice = await api.SignInAsOperatorAsync();

        var report = await backOffice.GetFromJsonAsync<TrialBalance>(
            "/api/v1/operations/trial-balance", Cancellation);

        report!.IsBalanced.ShouldBeTrue();
        report.Lines.Select(line => line.Currency).ShouldBe(["TRY", "EUR", "GBP", "USD"]);
    }

    [Fact]
    public async Task An_operator_can_look_up_the_transactions_of_one_wallet()
    {
        var customer = await api.NewCustomerAsync(balance: 100);
        var friend = await api.NewCustomerAsync();
        await customer.TransferAsync(friend, 30);
        await api.NewCustomerAsync(balance: 999);
        await friend.TransferAsync(customer, 10);
        var backOffice = await api.SignInAsOperatorAsync();

        var found = await backOffice.GetFromJsonAsync<List<TransactionOverview>>(
            $"/api/v1/operations/transactions?walletNumber={customer.WalletNumber}", Cancellation);

        found!.Select(transaction => (transaction.FromNumber, transaction.ToNumber, transaction.Amount)).ShouldBe(
        [
            (friend.WalletNumber, customer.WalletNumber, 10m),
            (customer.WalletNumber, friend.WalletNumber, 30m),
            (null, customer.WalletNumber, 100m),
        ]);
    }

    [Fact]
    public async Task Looking_up_a_mistyped_wallet_number_says_so()
    {
        var backOffice = await api.SignInAsOperatorAsync();

        var response = await backOffice.GetAsync("/api/v1/operations/transactions?walletNumber=MZ1", Cancellation);

        await response.ShouldBeRefusedAsync(HttpStatusCode.BadRequest, "Validation.Failed");
    }

    [Fact]
    public async Task Looking_up_a_wallet_that_does_not_exist_is_not_the_same_as_finding_nothing()
    {
        var backOffice = await api.SignInAsOperatorAsync();

        var response = await backOffice.GetAsync(
            $"/api/v1/operations/transactions?walletNumber={WalletNumber.Generate().Value}", Cancellation);

        await response.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "Wallet.NotFound");
    }
}
