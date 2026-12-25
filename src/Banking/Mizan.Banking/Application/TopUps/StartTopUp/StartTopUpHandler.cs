using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Banking.Application.TopUps.StartTopUp;

internal sealed class StartTopUpHandler(
    IWalletDirectory wallets,
    ITopUpRepository topUps,
    IPaymentPage paymentPage,
    ICurrentUser currentUser,
    BankTiming timing,
    TimeProvider clock)
    : ICommandHandler<StartTopUpCommand, StartedTopUp>
{
    public async Task<Result<StartedTopUp>> Handle(StartTopUpCommand command, CancellationToken cancellationToken)
    {
        var wallet = await wallets.FindAsync(command.WalletId, cancellationToken);
        if (wallet is null || wallet.OwnerId != currentUser.Id)
        {
            return TopUpErrors.WalletNotFound;
        }

        var started = TopUp.Start(wallet, command.Amount, clock.GetUtcNow(), timing.Patience);
        if (started.IsFailure)
        {
            return started.Error;
        }

        await topUps.AddAsync(started.Value, cancellationToken);
        return new StartedTopUp(started.Value.Id, paymentPage.AddressFor(started.Value));
    }
}
