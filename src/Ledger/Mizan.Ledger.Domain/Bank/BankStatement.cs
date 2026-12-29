using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Bank;

/// <summary>What the bank says about one of our accounts. If that is a lot, this is only a part of it.</summary>
/// <param name="Currency">There is one account for every currency.</param>
/// <param name="Until">What the ledger has booked before that has to be at the bank as well.</param>
/// <param name="LinesInAll">How many lines there are on the account until then, from the first day on.</param>
/// <param name="Lines">The ones that are in this part. Some of them may be known already.</param>
public sealed record BankStatement(
    Currency Currency, DateTimeOffset Until, long LinesInAll, IReadOnlyCollection<BankLine> Lines);
