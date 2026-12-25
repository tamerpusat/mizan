namespace Mizan.Banking.Domain.Wallets;

internal interface IWalletDirectory
{
    /// <summary>
    /// Remembers what the ledger has said about a wallet. News can overtake each other, so what is older than the latest is
    /// ignored.
    /// </summary>
    Task LearnAsync(KnownWallet wallet, DateTimeOffset asOf, CancellationToken cancellationToken);

    /// <returns>Null if there is no such wallet, or if the news about it is still on its way.</returns>
    Task<KnownWallet?> FindAsync(Guid id, CancellationToken cancellationToken);
}
