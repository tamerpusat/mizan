using Mizan.UseCases;

namespace Mizan.Ledger.Application.Wallets.GetMyWallets;

public sealed record GetMyWalletsQuery : IQuery<IReadOnlyList<WalletSummary>>;
