using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.SharedKernel;

namespace Mizan.Application.Wallets.GetMyWallets;

internal sealed class GetMyWalletsHandler(IWalletQueries wallets, ICurrentUser currentUser)
    : IQueryHandler<GetMyWalletsQuery, IReadOnlyList<WalletSummary>>
{
    public async Task<Result<IReadOnlyList<WalletSummary>>> Handle(
        GetMyWalletsQuery query, CancellationToken cancellationToken) =>
        Result.Success(await wallets.GetByOwnerAsync(currentUser.Id, cancellationToken));
}
