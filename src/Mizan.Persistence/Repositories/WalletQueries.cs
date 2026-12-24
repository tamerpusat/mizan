using Mizan.Application.Wallets;
using Mizan.Application.Wallets.GetStatement;

namespace Mizan.Persistence.Repositories;

internal sealed class WalletQueries(DbSession session) : IWalletQueries
{
    public Task<IReadOnlyList<WalletSummary>> GetByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        session.QueryAsync<WalletSummary>(Sql.Wallets.GetByOwner, new { OwnerId = ownerId }, cancellationToken);

    public Task<bool> IsOwnedByAsync(Guid walletId, Guid ownerId, CancellationToken cancellationToken) =>
        session.QuerySingleAsync<bool>(
            Sql.Wallets.IsOwnedBy, new { WalletId = walletId, OwnerId = ownerId }, cancellationToken);

    public Task<string?> GetOwnerNameAsync(Guid walletId, CancellationToken cancellationToken) =>
        session.QuerySingleOrDefaultAsync<string>(
            Sql.Wallets.GetOwnerName, new { WalletId = walletId }, cancellationToken);

    public Task<IReadOnlyList<StatementLine>> GetStatementAsync(
        Guid walletId, long? before, int limit, CancellationToken cancellationToken) =>
        session.QueryAsync<StatementLine>(
            Sql.Wallets.GetStatement,
            new { WalletId = walletId, Before = before ?? long.MaxValue, Limit = limit },
            cancellationToken);
}
