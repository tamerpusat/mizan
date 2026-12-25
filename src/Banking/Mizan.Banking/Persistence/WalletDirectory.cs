using Mizan.Banking.Domain.Wallets;
using Mizan.Database;

namespace Mizan.Banking.Persistence;

internal sealed class WalletDirectory(DbSession session) : IWalletDirectory
{
    public Task LearnAsync(KnownWallet wallet, DateTimeOffset asOf, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Wallets.Learn,
            new { wallet.Id, wallet.OwnerId, Currency = wallet.Currency.Code, wallet.IsFrozen, AsOf = asOf });
        return Task.CompletedTask;
    }

    public async Task<KnownWallet?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        (await session.QuerySingleOrDefaultAsync<WalletRow>(Sql.Wallets.Find, new { Id = id }, cancellationToken))
        ?.ToWallet();

    private sealed record WalletRow(Guid Id, Guid OwnerId, string Currency, bool IsFrozen)
    {
        public KnownWallet ToWallet() =>
            new(Id, OwnerId, SharedKernel.Currency.FromCode(Currency).Value, IsFrozen);
    }
}
