using Mizan.Banking.Domain.Payouts;
using Mizan.Banking.Domain.Statements;
using Mizan.Banking.Domain.TopUps;

namespace Mizan.Banking.Domain;

/// <summary>What the bank can be asked. What it says on its own comes as a message.</summary>
/// <remarks>
/// Every method throws a <see cref="BankUnavailableException"/> if there is no usable answer. The bank may have got the
/// question or not, so all that helps is to ask again.
/// </remarks>
internal interface IBank
{
    /// <summary>
    /// Asks the bank to pay. To ask once more is also the way to find out what has become of it: the bank does not pay
    /// again, and answers with the present state.
    /// </summary>
    Task<BankAnswer> OrderAsync(TransferOrder order, CancellationToken cancellationToken);

    /// <summary>Asks whether a customer has paid.</summary>
    Task<PaymentState> FindPaymentAsync(Guid reference, CancellationToken cancellationToken);

    /// <summary>Asks what the bank has booked on a day. If the day is not over, the answer goes as far as it can.</summary>
    /// <returns>A statement for each of our accounts.</returns>
    Task<IReadOnlyList<AccountStatement>> GetStatementsAsync(DateOnly day, CancellationToken cancellationToken);
}

internal sealed class BankUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
