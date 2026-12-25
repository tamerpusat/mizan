namespace Mizan.TestBank;

/// <param name="Reference">Chosen by the customer of the bank. The bank never carries out the same one twice.</param>
/// <param name="Name">Whose account it is.</param>
public sealed record TransferOrder(Guid Reference, decimal Amount, string Currency, string Iban, string Name);

/// <param name="Status">"pending", "executed" or "rejected".</param>
/// <param name="Reason">Why it was rejected, in one of the codes of ISO 20022.</param>
public sealed record Transfer(Guid Reference, string Status, string? Reason = null);
