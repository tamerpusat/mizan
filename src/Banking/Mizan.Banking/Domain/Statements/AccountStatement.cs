using Mizan.SharedKernel;

namespace Mizan.Banking.Domain.Statements;

/// <summary>What the bank has booked on one of our accounts since the beginning of a day.</summary>
/// <param name="Currency">There is one account for every currency.</param>
/// <param name="Until">How far it goes. What the bank has booked later is not on it.</param>
/// <param name="Lines">Every movement, in any order.</param>
internal sealed record AccountStatement(Currency Currency, DateTimeOffset Until, IReadOnlyList<StatementLine> Lines);

/// <param name="Id">The number that the bank has given to it.</param>
/// <param name="Reference">What we call it. Null if it did not come from us, such as a fee.</param>
/// <param name="Amount">More than zero if we have got the money, and less if we have paid it.</param>
/// <param name="BookedAt">When the money has moved.</param>
/// <param name="Text">What else the bank says about it.</param>
internal sealed record StatementLine(string Id, Guid? Reference, decimal Amount, DateTimeOffset BookedAt, string? Text);
