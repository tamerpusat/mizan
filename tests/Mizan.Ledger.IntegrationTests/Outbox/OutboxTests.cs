using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Mizan.Ledger.Application.Abstractions.Messaging;
using Mizan.Ledger.Application.Abstractions.Persistence;
using Mizan.Ledger.Application.Notifications;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Mizan.Ledger.Persistence.Outbox;
using Mizan.UseCases;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Ledger.IntegrationTests.Outbox;

public sealed class OutboxTests(PostgresServer server)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_second_worker_neither_repeats_nor_waits_for_what_the_first_is_doing()
    {
        var handler = new PausingHandler(pauseAt: 10);
        await using var app = await StartWithAsync(handler);
        var sender = await app.NewWalletAsync(balance: 100);
        var recipient = await app.NewWalletAsync(balance: 0);
        await ProcessAllAsync(app);

        // The first worker is stopped in the middle of an event.
        await app.TransferAsync(sender, recipient, 10);
        var firstWorker = ProcessAllAsync(app);
        await handler.Paused.WaitAsync(Patience, Cancellation);

        // The second one skips that event, handles the next, and then finds nothing left to do.
        await app.TransferAsync(sender, recipient, 20);
        await ProcessAllAsync(app).WaitAsync(Patience, Cancellation);
        (await AnnouncedAsync(app)).ShouldBe([20]);

        handler.Resume();
        await firstWorker.WaitAsync(Patience, Cancellation);
        (await AnnouncedAsync(app)).ShouldBe([10, 20]);
        (await CountAsync(app, "outbox_messages")).ShouldBe(0);
    }

    /// <summary>
    /// Several events are handled together. The regular handler writes a notification for each, and then the failing
    /// one throws, so what has been written for that event must not remain. What was written for the others must.
    /// </summary>
    [Fact]
    public async Task An_event_that_fails_is_retried_later_and_does_not_hold_up_the_others()
    {
        var handler = new FailingHandler(amount => amount is 20 or 50);
        await using var app = await StartWithAsync(handler);
        var sender = await app.NewWalletAsync(balance: 1_000);
        var recipient = await app.NewWalletAsync(balance: 0);
        await ProcessAllAsync(app);
        foreach (var amount in new[] { 10, 20, 30, 40, 50, 60, 70 })
        {
            await app.TransferAsync(sender, recipient, amount);
        }

        await ProcessAllAsync(app);
        (await AnnouncedAsync(app)).ShouldBe([10, 30, 40, 60, 70]);

        // Not yet: the retry is due after two seconds.
        handler.Repair();
        await ProcessAllAsync(app);
        (await AnnouncedAsync(app)).ShouldBe([10, 30, 40, 60, 70]);

        app.Clock.Advance(TimeSpan.FromSeconds(2));
        await ProcessAllAsync(app);
        (await AnnouncedAsync(app)).ShouldBe([10, 20, 30, 40, 50, 60, 70]);
        (await CountAsync(app, "outbox_messages")).ShouldBe(0);
    }

    [Fact]
    public async Task More_events_than_fit_into_one_batch_are_all_handled()
    {
        const int Payments = OutboxProcessor.BatchSize + 5;
        await using var app = await ApplicationHost.StartAsync(server);
        var sender = await app.NewWalletAsync(balance: Payments);
        var recipient = await app.NewWalletAsync(balance: 0);
        await ProcessAllAsync(app);
        for (var i = 0; i < Payments; i++)
        {
            (await app.TransferAsync(sender, recipient, 1)).IsSuccess.ShouldBeTrue();
        }

        await ProcessAllAsync(app);

        (await AnnouncedAsync(app)).Count.ShouldBe(Payments);
        (await CountAsync(app, "outbox_messages")).ShouldBe(0);
    }

    [Fact]
    public async Task A_payment_wakes_the_worker_and_a_refused_one_does_not()
    {
        await using var app = await ApplicationHost.StartAsync(server);
        var sender = await app.NewWalletAsync(balance: 100);
        var recipient = await app.NewWalletAsync(balance: 0);
        (await IsWokenAsync(app)).ShouldBeTrue("because of the 100 that were added");
        (await IsWokenAsync(app)).ShouldBeFalse("because once is enough");

        (await app.TransferAsync(sender, recipient, 1_000)).IsFailure.ShouldBeTrue();
        (await IsWokenAsync(app)).ShouldBeFalse();

        (await app.TransferAsync(sender, recipient, 10)).IsSuccess.ShouldBeTrue();
        (await IsWokenAsync(app)).ShouldBeTrue();
    }

    [Fact]
    public async Task An_event_that_never_succeeds_is_set_aside_with_its_error()
    {
        await using var app = await StartWithAsync(new FailingHandler(_ => true));
        var sender = await app.NewWalletAsync(balance: 100);
        var recipient = await app.NewWalletAsync(balance: 0);
        await ProcessAllAsync(app);
        await app.TransferAsync(sender, recipient, 10);

        for (var i = 0; i < OutboxProcessor.MaxAttempts + 3; i++)
        {
            await ProcessAllAsync(app);
            app.Clock.Advance(TimeSpan.FromHours(1));
        }

        var message = (await app.QueryAsync<SetAside>(
            "SELECT attempts, last_error, given_up_at IS NOT NULL AS given_up FROM outbox_messages")).ShouldHaveSingleItem();
        message.Attempts.ShouldBe(OutboxProcessor.MaxAttempts);
        message.LastError.ShouldContain("The mail server is down.");
        message.GivenUp.ShouldBeTrue();
    }

    [Fact]
    public async Task An_event_that_arrives_twice_notifies_once()
    {
        await using var app = await ApplicationHost.StartAsync(server);
        var wallet = await app.NewWalletAsync(balance: 0);
        var announcement = new Announcement(
            Guid.NewGuid(), NotificationKind.MoneyAdded, Money.Of(1, Currency.Try), app.Clock.GetUtcNow());

        for (var i = 0; i < 2; i++)
        {
            await app.InScopeAsync(async services =>
            {
                await using var transaction = services.GetRequiredService<IUnitOfWork>().Begin();
                await services.GetRequiredService<INotificationRepository>()
                    .NotifyOwnerAsync(wallet.Id, announcement, Cancellation);
                await transaction.CommitAsync(Cancellation);
                return true;
            });
        }

        (await CountAsync(app, "notifications")).ShouldBe(1);
    }

    [Fact]
    public async Task It_is_measured_how_late_the_news_is_and_how_often_it_fails()
    {
        var handler = new FailingHandler(_ => true);
        await using var app = await StartWithAsync(handler);
        var sender = await app.NewWalletAsync(balance: 100);
        var recipient = await app.NewWalletAsync(balance: 0);
        await ProcessAllAsync(app);
        using var delays = new MetricCollector<double>(app.Meters, Telemetry.Name, "mizan.outbox.delay");
        using var failures = new MetricCollector<long>(app.Meters, Telemetry.Name, "mizan.outbox.failures");
        await app.TransferAsync(sender, recipient, 10);

        // Nobody looks for three seconds, and then the first attempt fails. The second is due two seconds later.
        app.Clock.Advance(TimeSpan.FromSeconds(3));
        await ProcessAllAsync(app);
        delays.GetMeasurementSnapshot().ShouldBeEmpty();
        failures.GetMeasurementSnapshot().ShouldHaveSingleItem().Tags["mizan.event"].ShouldBe(nameof(MoneyTransferred));

        handler.Repair();
        app.Clock.Advance(TimeSpan.FromSeconds(2));
        await ProcessAllAsync(app);
        delays.GetMeasurementSnapshot().ShouldHaveSingleItem().Value.ShouldBe(5);
        failures.GetMeasurementSnapshot().Count.ShouldBe(1);
    }

    /// <summary>An event that failed waits on purpose. Only one that nobody has tried shows that the workers are behind.</summary>
    [Fact]
    public async Task What_is_waiting_can_be_told_apart()
    {
        await using var app = await StartWithAsync(new FailingHandler(_ => true));
        var sender = await app.NewWalletAsync(balance: 100);
        var recipient = await app.NewWalletAsync(balance: 0);
        await ProcessAllAsync(app);
        (await BacklogAsync(app)).ShouldBe(new OutboxBacklog(Waiting: 0, OldestUntried: null, GivenUp: 0));

        await app.TransferAsync(sender, recipient, 10);
        var transferredAt = app.Clock.GetUtcNow();
        app.Clock.Advance(TimeSpan.FromSeconds(1));
        await app.TransferAsync(sender, recipient, 20);
        (await BacklogAsync(app)).ShouldBe(new OutboxBacklog(Waiting: 2, OldestUntried: transferredAt, GivenUp: 0));

        await ProcessAllAsync(app);
        (await BacklogAsync(app)).ShouldBe(new OutboxBacklog(Waiting: 2, OldestUntried: null, GivenUp: 0));

        for (var i = 0; i < OutboxProcessor.MaxAttempts; i++)
        {
            app.Clock.Advance(TimeSpan.FromHours(1));
            await ProcessAllAsync(app);
        }

        (await BacklogAsync(app)).ShouldBe(new OutboxBacklog(Waiting: 0, OldestUntried: null, GivenUp: 2));
    }

    [Fact]
    public async Task The_trace_of_a_payment_goes_on_in_what_happens_because_of_it()
    {
        var spans = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == Telemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = span =>
            {
                lock (spans)
                {
                    spans.Add(span);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);
        await using var app = await ApplicationHost.StartAsync(server);
        var sender = await app.NewWalletAsync(balance: 100);
        var recipient = await app.NewWalletAsync(balance: 0);

        ActivityTraceId trace;
        using (var request = new Activity("request").Start())
        {
            trace = request.TraceId;
            await app.TransferAsync(sender, recipient, 10);
        }

        await ProcessAllAsync(app);

        lock (spans)
        {
            var payment = spans.Where(span => span.TraceId == trace).ToList();
            payment.Select(span => span.OperationName).ShouldBe(["TransferMoneyCommand", "process MoneyTransferred"]);
            payment[1].ParentSpanId.ShouldBe(payment[0].SpanId);
        }
    }

    private Task<ApplicationHost> StartWithAsync(INotificationHandler<DomainEventNotification<MoneyTransferred>> handler) =>
        ApplicationHost.StartAsync(server, services => services.AddSingleton(handler));

    private static async Task ProcessAllAsync(ApplicationHost app)
    {
        while (await app.InScopeAsync(services =>
            services.GetRequiredService<IOutboxProcessor>().ProcessBatchAsync(Cancellation)))
        {
        }
    }

    private static Task<OutboxBacklog> BacklogAsync(ApplicationHost app) => app.InScopeAsync(services =>
        services.GetRequiredService<IOutboxQueries>().GetBacklogAsync(Cancellation));

    /// <summary>The amounts of all payments that their recipients know about.</summary>
    private static Task<IReadOnlyList<decimal>> AnnouncedAsync(ApplicationHost app) => app.QueryAsync<decimal>(
        $"SELECT amount FROM notifications WHERE kind = '{NotificationKind.MoneyReceived}' ORDER BY amount");

    private static Task<bool> IsWokenAsync(ApplicationHost app) => app.InScopeAsync(services =>
        services.GetRequiredService<IOutboxSignal>().WaitAsync(TimeSpan.Zero, Cancellation));

    private static async Task<long> CountAsync(ApplicationHost app, string table) =>
        (await app.QueryAsync<long>($"SELECT count(*) FROM {table}")).Single();

    private sealed record SetAside(int Attempts, string LastError, bool GivenUp);

    private sealed class PausingHandler(decimal pauseAt) : INotificationHandler<DomainEventNotification<MoneyTransferred>>
    {
        private readonly TaskCompletionSource _paused = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _resumed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Paused => _paused.Task;

        public void Resume() => _resumed.SetResult();

        public async Task Handle(DomainEventNotification<MoneyTransferred> notification, CancellationToken cancellationToken)
        {
            if (notification.DomainEvent.Amount == pauseAt)
            {
                _paused.TrySetResult();
                await _resumed.Task;
            }
        }
    }

    private sealed class FailingHandler(Func<decimal, bool> failsAt)
        : INotificationHandler<DomainEventNotification<MoneyTransferred>>
    {
        private bool _isRepaired;

        public void Repair() => _isRepaired = true;

        public Task Handle(DomainEventNotification<MoneyTransferred> notification, CancellationToken cancellationToken) =>
            !_isRepaired && failsAt(notification.DomainEvent.Amount)
                ? throw new TimeoutException("The mail server is down.")
                : Task.CompletedTask;
    }
}
