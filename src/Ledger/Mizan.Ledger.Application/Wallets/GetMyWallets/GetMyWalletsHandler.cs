using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Wallets.GetMyWallets;

internal sealed class GetMyWalletsHandler(IWalletQueries wallets, ICurrentUser currentUser)
    : IQueryHandler<GetMyWalletsQuery, IReadOnlyList<WalletSummary>>
{
    public async Task<Result<IReadOnlyList<WalletSummary>>> Handle(
        GetMyWalletsQuery query, CancellationToken cancellationToken) =>
        Result.Success(await wallets.GetByOwnerAsync(currentUser.Id, cancellationToken));
}
