using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Mizan.Banking.Application.Statements;
using Mizan.Banking.Domain;
using Mizan.Banking.Domain.Payouts;
using Mizan.Banking.Domain.Statements;
using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Persistence;
using Mizan.Database;
using Mizan.Messaging;

namespace Mizan.Banking.Tests.Statements;

/// <summary>One night after the other, without waiting for them.</summary>
public sealed class NightTests(PostgresServer server) : IAsyncLifetime
{
    private static readonly TimeSpan Istanbul = TimeSpan.FromHours(3);

    /// <summary>The migration begins with the present day, so the tests do the same.</summary>
    private readonly FakeTimeProvider _clock = new(DateTimeOffset.UtcNow.AddMinutes(1));
    private readonly HonestBank _bank = new();
    private ServiceProvider _services = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var database = await server.CreateMigratedDatabaseAsync(typeof(Sql).Assembly, typeof(Messaging.DependencyInjection).Assembly);
        _services = new ServiceCollection()
            .AddLogging()
            .AddMetrics()
            .AddSingleton<TimeProvider>(_clock)
            .AddPersistence(database)
            .AddMessaging("banking", "amqp://nowhere")
            .AddOutbox()
            .AddInbox(typeof(Sql).Assembly)
            .AddSingleton<IBank>(_bank)
            .AddSingleton(new Application.BankTiming(TimeSpan.FromMinutes(1)))
            .AddScoped<StatementDesk>()
            .BuildServiceProvider();
        _bank.Clock = _clock;
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task Every_night_the_day_that_is_over_is_fetched()
    {
        var (today, midnight) = (Today, EndOfToday);

        // Once in the beginning, to see whether the bank can be reached at all.
        (await WorkAsync()).ShouldBe([today]);

        _clock.SetUtcNow(midnight.AddMinutes(29));
        (await WorkAsync()).ShouldBeEmpty();

        _clock.SetUtcNow(midnight.AddMinutes(30));
        (await WorkAsync()).ShouldBe([today]);

        _clock.SetUtcNow(midnight.AddDays(1).AddMinutes(30));
        (await WorkAsync()).ShouldBe([today.AddDays(1)]);
    }

    /// <summary>However long nobody was there, in the end the ledger has seen the statement of every single day.</summary>
    [Fact]
    public async Task Nights_that_were_missed_are_made_up_for()
    {
        var today = Today;
        await WorkAsync();

        _clock.SetUtcNow(EndOfToday.AddDays(4).AddHours(1));

        (await WorkAsync()).ShouldBe([today, today.AddDays(1), today.AddDays(2), today.AddDays(3), today.AddDays(4)]);

        // The first time, today was not over yet. The bank books one line on every day.
        (await GetLinesInAllAsync()).ShouldBe([1, 1, 2, 3, 4, 5]);
    }

    [Fact]
    public async Task While_the_bank_does_not_answer_the_day_is_not_over()
    {
        var today = Today;
        await WorkAsync();
        _clock.SetUtcNow(EndOfToday.AddMinutes(30));
        _bank.IsAway = true;

        (await WorkAsync()).ShouldBe([today]);
        (await WorkAsync()).ShouldBeEmpty();
        _clock.Advance(TimeSpan.FromMinutes(5));
        _bank.IsAway = false;

        (await WorkAsync()).ShouldBe([today]);
    }

    /// <summary>Two instances can work at the same time. One of them is enough for this.</summary>
    [Fact]
    public async Task What_one_is_asking_for_the_others_do_not()
    {
        var thinking = new TaskCompletionSource();
        _bank.WillThinkOnce(thinking.Task);
        await using var one = _services.CreateAsyncScope();
        var asking = one.ServiceProvider.GetRequiredService<StatementDesk>().ServeNextAsync(Cancellation);
        await Eventually.GetAsync(() => Task.FromResult(_bank.AskedFor.Count), count => count > 0);

        await using var other = _services.CreateAsyncScope();
        (await other.ServiceProvider.GetRequiredService<StatementDesk>().ServeNextAsync(Cancellation)).ShouldBeFalse();

        thinking.SetResult();
        (await asking).ShouldBeTrue();
        _bank.AskedFor.ShouldHaveSingleItem();
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetUtcNow().ToOffset(Istanbul).DateTime);

    private DateTimeOffset EndOfToday =>
        new DateTimeOffset(Today.AddDays(1).ToDateTime(TimeOnly.MinValue), Istanbul).ToUniversalTime();

    /// <summary>Does everything that there is to do at the moment.</summary>
    /// <returns>The days for which the bank was asked.</returns>
    private async Task<IReadOnlyList<DateOnly>> WorkAsync()
    {
        _bank.AskedFor.Clear();
        while (true)
        {
            await using var scope = _services.CreateAsyncScope();
            if (!await scope.ServiceProvider.GetRequiredService<StatementDesk>().ServeNextAsync(Cancellation))
            {
                return [.. _bank.AskedFor];
            }
        }
    }

    /// <returns>What every message to the ledger says about the number of lines until then.</returns>
    private async Task<IReadOnlyList<long>> GetLinesInAllAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<DbSession>().QueryAsync<long>(
            """
            SELECT (payload::jsonb ->> 'linesInAll')::bigint
            FROM messaging.outbox
            WHERE name = 'ledger.commands.record-statement.v1'
            ORDER BY (payload::jsonb ->> 'until')::timestamptz
            """,
            parameters: null,
            Cancellation);
    }

    /// <summary>Has nothing to hide, and little to say: there is a fee for every day.</summary>
    private sealed class HonestBank : IBank
    {
        private Task _thinking = Task.CompletedTask;

        public TimeProvider Clock { get; set; } = TimeProvider.System;

        public List<DateOnly> AskedFor { get; } = [];

        public bool IsAway { get; set; }

        /// <summary>The next answer takes until then. The ones after that come at once.</summary>
        public void WillThinkOnce(Task until) => _thinking = until;

        public async Task<IReadOnlyList<AccountStatement>> GetStatementsAsync(DateOnly day, CancellationToken cancellationToken)
        {
            AskedFor.Add(day);
            await Interlocked.Exchange(ref _thinking, Task.CompletedTask);
            if (IsAway)
            {
                throw new BankUnavailableException("Nobody is there.");
            }

            var end = new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), Istanbul).ToUniversalTime();
            var now = Clock.GetUtcNow();
            var fee = new StatementLine($"{day:O}", null, -1, end.AddHours(-23), "Fee");
            return [new AccountStatement(Currency.Try, now < end ? now : end, [fee])];
        }

        public Task<BankAnswer> OrderAsync(TransferOrder order, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<PaymentState> FindPaymentAsync(Guid reference, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
