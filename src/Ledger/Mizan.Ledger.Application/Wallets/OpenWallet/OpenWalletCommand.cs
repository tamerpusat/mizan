using Mizan.UseCases;

namespace Mizan.Ledger.Application.Wallets.OpenWallet;

public sealed record OpenWalletCommand(string Currency) : ICommand<WalletSummary>;
