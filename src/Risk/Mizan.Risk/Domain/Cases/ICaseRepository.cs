namespace Mizan.Risk.Domain.Cases;

/// <summary>
/// Whoever changes a case has to hold its wallet, so that nobody can decide about one while a message makes it worse.
/// </summary>
internal interface ICaseRepository
{
    Task AddAsync(RiskCase opened, CancellationToken cancellationToken);

    /// <summary>
    /// Saves what has changed. Whoever has decided has also looked at everything that the wallet did before, so none of
    /// that counts again.
    /// </summary>
    Task UpdateAsync(RiskCase changed, CancellationToken cancellationToken);

    /// <summary>Holds the wallet until the transaction ends.</summary>
    Task<RiskCase?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>For those who hold the wallet already.</summary>
    Task<RiskCase?> FindOpenAsync(Guid walletId, CancellationToken cancellationToken);
}
