using Mizan.Banking.Application.Messages;
using Mizan.Banking.Domain.Statements;

namespace Mizan.Banking.Tests.Domain;

public sealed class StatementPartTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 1, 16, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Every part says how many lines there are in all, because nobody knows which of them arrives last.</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(RecordStatement.MostLines, 1)]
    [InlineData(RecordStatement.MostLines + 1, 2)]
    [InlineData((RecordStatement.MostLines * 3) - 1, 3)]
    public void A_long_statement_is_sent_in_parts(int lines, int expected)
    {
        var statement = new AccountStatement(
            Currency.Try,
            Midnight,
            [.. Enumerable.Range(0, lines).Select(number => new StatementLine($"{number}", null, number + 1, Midnight, null))]);

        var parts = RecordStatement.PartsOf(statement, linesInAll: 123_456).ToList();

        parts.Count.ShouldBe(expected);
        parts.SelectMany(part => part.Lines).ShouldBe(statement.Lines);
        parts.ShouldAllBe(part => part.Lines.Count <= RecordStatement.MostLines);
        parts.ShouldAllBe(part => part.Currency == "TRY" && part.Until == Midnight && part.LinesInAll == 123_456);
    }
}
