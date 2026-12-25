namespace Mizan.Banking.Domain.Payouts;

/// <param name="Status">What has become of the transfer. Never "Waiting".</param>
/// <param name="Reason">Why the bank has rejected it. Null otherwise.</param>
internal sealed record BankAnswer(PayoutStatus Status, RejectionReason? Reason = null);
