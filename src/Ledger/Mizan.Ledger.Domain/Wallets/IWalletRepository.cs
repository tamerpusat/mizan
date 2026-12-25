namespace Mizan.Ledger.Domain.Wallets;

public interface IWalletRepository
{
    /// <summary>Saves a new wallet and its domain events.</summary>
    /// <returns>False if the owner already has a wallet in this currency. Then nothing is saved.</returns>
    Task<bool> TryAddAsync(Wallet wallet, CancellationToken cancellationToken);

    Task<Guid?> FindIdAsync(WalletNumber number, CancellationToken cancellationToken);

    /// <summary>
    /// Loads the wallets and locks them until the transaction ends. Locks are always taken in the same
    /// order, so two transfers between the same wallets in opposite directions cannot deadlock.
    /// </summary>
    Task<IReadOnlyList<Wallet>> GetForUpdateAsync(
        IReadOnlyCollection<Guid> walletIds, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the balance, the status and the wallet's domain events. It must have been loaded for update.
    /// </summary>
    Task UpdateAsync(Wallet wallet, CancellationToken cancellationToken);
}
