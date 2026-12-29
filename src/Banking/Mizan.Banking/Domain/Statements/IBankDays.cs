namespace Mizan.Banking.Domain.Statements;

internal interface IBankDays
{
    /// <summary>Loads the day that is not finished, and locks it until the transaction ends. There is always one.</summary>
    Task<BankDay> GetCurrentForUpdateAsync(CancellationToken cancellationToken);

    Task AddAsync(BankDay day, CancellationToken cancellationToken);

    Task UpdateAsync(BankDay day, CancellationToken cancellationToken);
}
