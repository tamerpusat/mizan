using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.SetWalletStatus;

internal sealed class SetWalletStatusHandler(IWalletRepository wallets, TimeProvider clock)
    : ICommandHandler<SetWalletStatusCommand>
{
    public async Task<Result> Handle(SetWalletStatusCommand command, CancellationToken cancellationToken)
    {
        var number = WalletNumber.Parse(command.WalletNumber);
        if (number.IsFailure)
        {
            return number.Error;
        }

        var walletId = await wallets.FindIdAsync(number.Value, cancellationToken);
        if (walletId is null)
        {
            return WalletErrors.NotFound;
        }

        var wallet = (await wallets.GetForUpdateAsync([walletId.Value], cancellationToken)).Single();

        var now = clock.GetUtcNow();
        var changed = command.Status == WalletStatus.Frozen ? wallet.Freeze(now) : wallet.Unfreeze(now);
        if (changed.IsFailure)
        {
            return changed;
        }

        await wallets.UpdateAsync(wallet, cancellationToken);
        return Result.Success();
    }
}
