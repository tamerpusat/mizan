using Mizan.Application.Abstractions.Messaging;
using Mizan.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Application.Operations.SetWalletStatus;

internal sealed class SetWalletStatusHandler(IWalletRepository wallets) : ICommandHandler<SetWalletStatusCommand>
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

        var changed = command.Status == WalletStatus.Frozen ? wallet.Freeze() : wallet.Unfreeze();
        if (changed.IsFailure)
        {
            return changed;
        }

        await wallets.UpdateAsync(wallet, cancellationToken);
        return Result.Success();
    }
}
