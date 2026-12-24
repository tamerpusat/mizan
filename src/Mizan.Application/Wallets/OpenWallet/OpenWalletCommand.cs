using Mizan.Application.Abstractions.Messaging;

namespace Mizan.Application.Wallets.OpenWallet;

public sealed record OpenWalletCommand(string Currency) : ICommand<WalletSummary>;
