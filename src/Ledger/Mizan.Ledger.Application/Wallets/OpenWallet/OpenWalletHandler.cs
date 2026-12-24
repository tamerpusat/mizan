using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Wallets.OpenWallet;

internal sealed class OpenWalletHandler(IWalletRepository wallets, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<OpenWalletCommand, WalletSummary>
{
    public async Task<Result<WalletSummary>> Handle(OpenWalletCommand command, CancellationToken cancellationToken)
    {
        var currency = Currency.FromCode(command.Currency);
        if (currency.IsFailure)
        {
            return currency.Error;
        }

        var wallet = Wallet.Open(currentUser.Id, currency.Value, clock.GetUtcNow());

        return await wallets.TryAddAsync(wallet, cancellationToken)
            ? WalletSummary.From(wallet)
            : WalletErrors.AlreadyOpened(currency.Value);
    }
}
