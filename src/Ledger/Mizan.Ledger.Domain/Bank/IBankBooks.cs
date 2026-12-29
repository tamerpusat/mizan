using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Bank;

/// <summary>What the bank has booked, as far as it has told us, next to what the ledger has booked itself.</summary>
public interface IBankBooks
{
    /// <summary>Adds what is not there yet.</summary>
    /// <returns>
    /// Whether everything has arrived that the bank has booked. Only then does anybody know what it has not booked.
    /// </returns>
    Task<bool> RecordAsync(BankStatement statement, CancellationToken cancellationToken);

    /// <summary>What both sides agree on is not looked at again, and everything else is carried forward.</summary>
    Task CloseAsync(Currency currency, CancellationToken cancellationToken);

    /// <returns>Null if both say the same.</returns>
    Task<BankDifference?> FindDifferenceAsync(Guid reference, CancellationToken cancellationToken);

    Task AddAsync(Explanation explanation, CancellationToken cancellationToken);
}
