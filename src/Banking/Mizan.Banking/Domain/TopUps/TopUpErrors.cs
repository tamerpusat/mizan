using Mizan.SharedKernel;

namespace Mizan.Banking.Domain.TopUps;

internal static class TopUpErrors
{
    public static readonly Error NotFound = Error.NotFound("TopUp.NotFound", "There is no such payment.");

    public static readonly Error WalletNotFound = Error.NotFound("Wallet.NotFound", "There is no such wallet.");

    public static readonly Error WalletFrozen =
        Error.BusinessRule("Wallet.Frozen", "The wallet is frozen. Contact support to use it again.");
}
