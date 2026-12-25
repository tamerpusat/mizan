namespace Mizan.Banking.Domain.TopUps;

internal interface ITopUpRepository
{
    Task AddAsync(TopUp topUp, CancellationToken cancellationToken);

    Task<TopUp?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loads it and locks it until the transaction ends.</summary>
    Task<TopUp?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Saves what has changed. If the money has arrived, the ledger gets to know it.</summary>
    Task UpdateAsync(TopUp topUp, CancellationToken cancellationToken);
}
