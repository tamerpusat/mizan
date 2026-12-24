using Mizan.Application.Abstractions.Messaging;

namespace Mizan.Application.Wallets.GetMyWallets;

public sealed record GetMyWalletsQuery : IQuery<IReadOnlyList<WalletSummary>>;
