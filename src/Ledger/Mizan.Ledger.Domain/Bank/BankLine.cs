using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Bank;

/// <summary>Money that has moved on one of our accounts at the bank, as the bank has booked it.</summary>
/// <param name="Id">The number that the bank has given to it.</param>
/// <param name="Reference">
/// The deposit or the withdrawal that it belongs to. Null if it does not come from us, such as a fee.
/// </param>
/// <param name="Amount">More than zero if we have got the money, and less if we have paid it.</param>
/// <param name="BookedAt">When it has moved.</param>
/// <param name="Text">What else the bank says about it.</param>
public sealed record BankLine(string Id, Guid? Reference, Money Amount, DateTimeOffset BookedAt, string? Text);
