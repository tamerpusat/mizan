using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Wallets.OpenWallet;

internal sealed class OpenWalletHandler(
    IUserRepository users, IWalletRepository wallets, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<OpenWalletCommand, WalletSummary>
{
    public async Task<Result<WalletSummary>> Handle(OpenWalletCommand command, CancellationToken cancellationToken)
    {
        var currency = Currency.FromCode(command.Currency);
        if (currency.IsFailure)
        {
            return currency.Error;
        }

        var owner = await users.GetAsync(currentUser.Id, cancellationToken);
        var wallet = Wallet.Open(owner, currency.Value, clock.GetUtcNow());

        return await wallets.TryAddAsync(wallet, cancellationToken)
            ? WalletSummary.From(wallet)
            : WalletErrors.AlreadyOpened(currency.Value);
    }
}
