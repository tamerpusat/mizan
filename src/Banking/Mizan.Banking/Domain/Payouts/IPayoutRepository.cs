namespace Mizan.Banking.Domain.Payouts;

internal interface IPayoutRepository
{
    Task AddAsync(Payout payout, CancellationToken cancellationToken);

    /// <summary>Loads the payout and locks it until the transaction ends.</summary>
    Task<Payout?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Saves what has changed. If the payout is finished, the ledger gets to know it.</summary>
    Task UpdateAsync(Payout payout, CancellationToken cancellationToken);
}
