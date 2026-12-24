namespace Mizan.Ledger.Domain.Transactions;

public interface ILedgerRepository
{
    /// <summary>Appends the transaction, its entries and its domain events.</summary>
    Task AddAsync(LedgerTransaction transaction, CancellationToken cancellationToken);

    Task<LedgerTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken);

    Task<bool> IsReversedAsync(Guid transactionId, CancellationToken cancellationToken);

    /// <summary>Sums what the wallet has sent since the given moment, leaving out transfers that were reversed.</summary>
    Task<Money> GetSentSinceAsync(
        Guid walletId, Currency currency, DateTimeOffset since, CancellationToken cancellationToken);

    Task<SettlementAccount> GetSettlementAccountAsync(Currency currency, CancellationToken cancellationToken);
}
