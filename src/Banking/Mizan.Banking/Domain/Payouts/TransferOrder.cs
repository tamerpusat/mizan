namespace Mizan.Banking.Domain.Payouts;

/// <param name="Reference">Under this one the bank knows the transfer. However often it gets the same, it pays once.</param>
/// <param name="Amount">How much it has to pay.</param>
/// <param name="Currency">The currency of the amount.</param>
/// <param name="Iban">Where the money has to go.</param>
/// <param name="RecipientName">Whose account that has to be. The bank refuses if it belongs to somebody else.</param>
internal sealed record TransferOrder(
    Guid Reference, decimal Amount, string Currency, string Iban, string RecipientName);
