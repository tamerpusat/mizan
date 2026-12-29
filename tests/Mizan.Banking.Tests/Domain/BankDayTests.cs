using Mizan.Banking.Domain.Statements;

namespace Mizan.Banking.Tests.Domain;

public sealed class BankDayTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 1, 16, 0, 0, 0, TimeSpan.FromHours(3));

    private readonly BankDay _day = BankDay.Restore(
        new(2026, 1, 15),
        Midnight,
        linesBefore: new Dictionary<string, long> { ["TRY"] = 100, ["USD"] = 20 },
        nextStepAt: Midnight.AddHours(-12),
        requestedAt: null);

    [Fact]
    public void Until_the_day_is_over_the_bank_is_only_asked_once_more()
    {
        _day.Learn(Until(Midnight.AddHours(-12)), now: Midnight.AddHours(-12)).ShouldBeNull();

        _day.NextStepAt.ShouldBe(Midnight.AddMinutes(30));
    }

    [Fact]
    public void When_the_day_is_over_the_next_one_begins()
    {
        var next = _day.Learn(Until(Midnight), now: Midnight.AddMinutes(30)).ShouldNotBeNull();

        _day.NextStepAt.ShouldBeNull();
        (next.Day, next.EndsAt, next.NextStepAt).ShouldBe(
            (new DateOnly(2026, 1, 16), Midnight.AddDays(1), Midnight.AddDays(1).AddMinutes(30)));
    }

    /// <summary>Otherwise it would be asked without a break, from half past twelve on.</summary>
    [Fact]
    public void A_bank_that_needs_longer_to_close_its_books_gets_the_time()
    {
        var now = Midnight.AddMinutes(30);

        _day.Learn(Until(Midnight.AddMinutes(-1)), now).ShouldBeNull();

        _day.NextStepAt.ShouldBe(now.AddMinutes(5));
    }

    [Fact]
    public void A_bank_that_gives_no_answer_is_asked_again()
    {
        _day.WaitLonger(Midnight);

        _day.NextStepAt.ShouldBe(Midnight.AddMinutes(5));
    }

    /// <summary>They want to see what has happened until now, and not what the bank has begun to write down a moment ago.</summary>
    [Fact]
    public void Whoever_asks_while_the_bank_is_answering_gets_an_answer_of_their_own()
    {
        var now = Midnight.AddHours(-2);
        _day.Request(now);

        _day.Learn(Until(now.AddSeconds(-1)), now);
        _day.NextStepAt.ShouldBe(now);

        _day.Learn(Until(now.AddSeconds(1)), now.AddSeconds(1));
        _day.NextStepAt.ShouldBe(Midnight.AddMinutes(30));
    }

    /// <summary>Shortly after midnight, the statement of yesterday comes first.</summary>
    [Fact]
    public void Whoever_asks_shortly_after_midnight_wants_to_see_the_new_day()
    {
        var now = Midnight.AddMinutes(10);
        _day.Request(now);

        _day.Learn(Until(Midnight), now).ShouldNotBeNull().NextStepAt.ShouldBe(now);
    }

    /// <summary>
    /// The ledger is told how many lines there are in all, to know whether it has got everything. Not every bank says something
    /// about an account on which nothing has moved.
    /// </summary>
    [Fact]
    public void The_lines_of_all_days_are_counted()
    {
        var (lira, euro) = (Statement(Currency.Try, Midnight, lines: 3), Statement(Currency.Eur, Midnight, lines: 2));
        (_day.CountLines(lira), _day.CountLines(euro)).ShouldBe((103, 2));

        var next = _day.Learn([lira, euro], now: Midnight.AddMinutes(30)).ShouldNotBeNull();

        next.LinesBefore.ShouldBe(
            new Dictionary<string, long> { ["TRY"] = 103, ["USD"] = 20, ["EUR"] = 2 }, ignoreOrder: true);
        next.CountLines(lira).ShouldBe(106);
    }

    private static AccountStatement[] Until(DateTimeOffset until) => [Statement(Currency.Try, until, lines: 0)];

    private static AccountStatement Statement(Currency currency, DateTimeOffset until, int lines) => new(
        currency,
        until,
        [.. Enumerable.Range(1, lines).Select(number => new StatementLine($"{number}", null, number, until, null))]);
}
