using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

public interface ILedgerRepository
{
    /// <summary>Appends the transaction, its entries and its domain events.</summary>
    Task AddAsync(LedgerTransaction transaction, CancellationToken cancellationToken);

    Task<LedgerTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken);

    /// <returns>What has become of the transaction: whether it was undone or completed. Null if nothing has.</returns>
    Task<TransactionType?> FindFollowUpAsync(Guid transactionId, CancellationToken cancellationToken);

    /// <summary>
    /// Sums what the wallet has sent and what was withdrawn from it since the given moment, leaving out what came back.
    /// </summary>
    Task<Money> GetSentSinceAsync(
        Guid walletId, Currency currency, DateTimeOffset since, CancellationToken cancellationToken);

    Task<HouseAccounts> GetHouseAccountsAsync(Currency currency, CancellationToken cancellationToken);
}
