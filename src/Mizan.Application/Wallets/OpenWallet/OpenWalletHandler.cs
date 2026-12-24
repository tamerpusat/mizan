using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.Domain.Ledger;
using Mizan.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Application.Wallets.OpenWallet;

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
