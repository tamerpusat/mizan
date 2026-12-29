namespace Mizan.Banking.Domain.Statements;

/// <summary>
/// A day at the bank, whose statement has to be fetched when it is over. Every day is followed by the next one. So none is
/// left out, however long nobody was there to ask.
/// </summary>
internal sealed class BankDay
{
    /// <summary>After midnight, the bank needs a moment to close its books.</summary>
    private static readonly TimeSpan TimeToClose = TimeSpan.FromMinutes(30);

    /// <summary>How long to wait if the bank has nothing to say yet, or cannot be reached.</summary>
    private static readonly TimeSpan Pause = TimeSpan.FromMinutes(5);

    private BankDay(
        DateOnly day,
        DateTimeOffset endsAt,
        IReadOnlyDictionary<string, long> linesBefore,
        DateTimeOffset? nextStepAt,
        DateTimeOffset? requestedAt)
    {
        Day = day;
        EndsAt = endsAt;
        LinesBefore = linesBefore;
        NextStepAt = nextStepAt;
        RequestedAt = requestedAt;
    }

    public DateOnly Day { get; }

    public DateTimeOffset EndsAt { get; }

    /// <summary>How many lines there were on the days before, for the account in every currency.</summary>
    public IReadOnlyDictionary<string, long> LinesBefore { get; }

    /// <summary>When the bank has to be asked. Null if it has said everything about this day.</summary>
    public DateTimeOffset? NextStepAt { get; private set; }

    /// <summary>When somebody has wanted to know how things are, without waiting for the end of the day.</summary>
    public DateTimeOffset? RequestedAt { get; private set; }

    /// <summary>Rebuilds a stored one.</summary>
    public static BankDay Restore(
        DateOnly day,
        DateTimeOffset endsAt,
        IReadOnlyDictionary<string, long> linesBefore,
        DateTimeOffset? nextStepAt,
        DateTimeOffset? requestedAt) =>
        new(day, endsAt, linesBefore, nextStepAt, requestedAt);

    public void Request(DateTimeOffset now)
    {
        RequestedAt = now;
        NextStepAt = now;
    }

    /// <param name="statement">What the bank has booked on this day.</param>
    /// <returns>How many lines there are on this account in all, from the first day on.</returns>
    public long CountLines(AccountStatement statement) =>
        LinesBefore.GetValueOrDefault(statement.Currency.Code) + statement.Lines.Count;

    /// <summary>The bank has said what it has booked.</summary>
    /// <param name="statements">One for every account.</param>
    /// <param name="now">When it has said so.</param>
    /// <returns>The next day, if this one is over and nothing can be added to it any more.</returns>
    public BankDay? Learn(IReadOnlyCollection<AccountStatement> statements, DateTimeOffset now)
    {
        var until = statements.Min(statement => statement.Until);

        // Somebody has asked while the bank was already answering. They want to see what has happened since then.
        var isOutdated = RequestedAt > until;
        if (until < EndsAt)
        {
            NextStepAt = isOutdated ? now : Later(EndsAt + TimeToClose, now + Pause);
            return null;
        }

        NextStepAt = null;
        var endOfNext = EndsAt.AddDays(1);
        return new BankDay(
            Day.AddDays(1),
            endOfNext,
            linesBefore: statements
                .Select(statement => KeyValuePair.Create(statement.Currency.Code, CountLines(statement)))
                .UnionBy(LinesBefore, account => account.Key)
                .ToDictionary(),
            nextStepAt: isOutdated ? now : endOfNext + TimeToClose,
            requestedAt: RequestedAt);
    }

    public void WaitLonger(DateTimeOffset now) => NextStepAt = now + Pause;

    private static DateTimeOffset Later(DateTimeOffset one, DateTimeOffset other) => one > other ? one : other;
}
