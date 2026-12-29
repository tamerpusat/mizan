using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.Domain.Bank;
using Mizan.UseCases.Messaging;
using NSubstitute;

namespace Mizan.Ledger.UnitTests.Application;

public sealed class RecordStatementTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 1, 16, 0, 0, 0, TimeSpan.Zero);

    private readonly IBankBooks _bank = Substitute.For<IBankBooks>();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>
    /// If our clock is a little behind that of the bank, we book something at 23:59:59 that the bank has booked on the next
    /// day. Nobody should have to look into that.
    /// </summary>
    [Fact]
    public async Task What_was_booked_shortly_before_the_end_is_expected_on_the_next_statement()
    {
        var line = new StatementLineInMessage("1", 25.50m, Midnight, Guid.NewGuid(), "Rent");

        await HearAsync(line);

        await _bank.Received().RecordAsync(
            Arg.Is<BankStatement>(statement =>
                statement.Until == Midnight.AddSeconds(-10)
                && statement.LinesInAll == 7
                && statement.Lines.Single() == new BankLine("1", line.Reference, Money.Of(25.50m, Currency.Try), Midnight, "Rent")),
            Cancellation);
    }

    /// <summary>Otherwise everything that has not arrived yet would seem to be missing.</summary>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task The_books_are_not_closed_before_everything_has_arrived(bool isComplete, int closed)
    {
        _bank.RecordAsync(default!, Cancellation).ReturnsForAnyArgs(isComplete);

        await HearAsync();

        await _bank.Received(closed).CloseAsync(Currency.Try, Cancellation);
    }

    private Task HearAsync(params StatementLineInMessage[] lines) =>
        new RecordStatementHandler(_bank, new ClockTolerance(TimeSpan.FromSeconds(10))).HandleAsync(
            new RecordStatementMessage("TRY", Midnight, LinesInAll: 7, lines),
            new MessageContext(Guid.NewGuid(), Midnight),
            Cancellation);
}
