using Mizan.Application.Wallets.GetStatement;

namespace Mizan.Application.Wallets;

/// <summary>The read side: returns what a screen needs directly, without going through the domain model.</summary>
public interface IWalletQueries
{
    Task<IReadOnlyList<WalletSummary>> GetByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<bool> IsOwnedByAsync(Guid walletId, Guid ownerId, CancellationToken cancellationToken);

    Task<string?> GetOwnerNameAsync(Guid walletId, CancellationToken cancellationToken);

    /// <param name="before">Return entries older than this one, or the newest ones if null.</param>
    Task<IReadOnlyList<StatementLine>> GetStatementAsync(
        Guid walletId, long? before, int limit, CancellationToken cancellationToken);
}
