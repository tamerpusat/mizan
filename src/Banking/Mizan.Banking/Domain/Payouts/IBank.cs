namespace Mizan.Banking.Domain.Payouts;

internal interface IBank
{
    /// <summary>
    /// Asks the bank to pay. To ask once more is also the way to find out what has become of it: the bank does not pay
    /// again, and answers with the present state.
    /// </summary>
    /// <exception cref="BankUnavailableException">
    /// There was no usable answer. The bank may have got the order or not, so all that helps is to ask again.
    /// </exception>
    Task<BankAnswer> OrderAsync(TransferOrder order, CancellationToken cancellationToken);
}

/// <param name="Status">What has become of the transfer. Never "Waiting".</param>
/// <param name="Reason">Why the bank has rejected it. Null otherwise.</param>
internal sealed record BankAnswer(PayoutStatus Status, RejectionReason? Reason = null);

internal sealed class BankUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
