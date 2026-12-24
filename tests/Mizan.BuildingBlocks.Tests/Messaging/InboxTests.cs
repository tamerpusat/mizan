using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Mizan.Database;
using Mizan.Messaging.Inbox;
using Mizan.Messaging.Monitoring;
using Mizan.UseCases.Diagnostics;
using MessagingSql = Mizan.Messaging.Sql;

namespace Mizan.BuildingBlocks.Tests.Messaging;

/// <summary>What happens to a message after it has arrived.</summary>
public sealed class InboxTests(PostgresServer server)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_second_worker_neither_repeats_nor_waits_for_what_the_first_is_doing()
    {
        var paused = new TaskCompletionSource();
        var resumed = new TaskCompletionSource();
        await using var service = await StartAsync(async text =>
        {
            if (text == "slow")
            {
                paused.TrySetResult();
                await resumed.Task;
            }
        });

        // The first worker is stopped in the middle of a message.
        await service.ReceiveAsync("slow");
        var firstWorker = service.HandleAllAsync();
        await paused.Task.WaitAsync(Patience, Cancellation);

        // The second one skips that message, handles the next, and then finds nothing left to do.
        await service.ReceiveAsync("quick");
        await service.HandleAllAsync().WaitAsync(Patience, Cancellation);
        (await service.NotesAsync()).ShouldBe(["quick"]);

        resumed.SetResult();
        await firstWorker.WaitAsync(Patience, Cancellation);
        (await service.NotesAsync()).ShouldBe(["quick", "slow"]);
        (await BacklogAsync(service)).ToHandle.ShouldBe(0);
    }

    /// <summary>
    /// Several messages are handled together. The handler writes something for each of them before it throws. For the one
    /// that fails, nothing of that must remain. For the others, all of it must.
    /// </summary>
    [Fact]
    public async Task A_message_that_fails_is_tried_again_later_and_does_not_hold_up_the_others()
    {
        var isBroken = true;
        await using var service = await StartAsync(text => isBroken && text is "b" or "e" ? Fail() : Task.CompletedTask);
        await service.ReceiveAsync("a", "b", "c", "d", "e", "f", "g");

        await service.HandleAllAsync();
        (await service.NotesAsync()).ShouldBe(["a", "c", "d", "f", "g"]);

        // Not yet: the next attempt is due after two seconds.
        isBroken = false;
        await service.HandleAllAsync();
        (await service.NotesAsync()).ShouldBe(["a", "c", "d", "f", "g"]);

        service.Clock.Advance(TimeSpan.FromSeconds(2));
        await service.HandleAllAsync();
        (await service.NotesAsync()).ShouldBe(["a", "b", "c", "d", "e", "f", "g"]);
        (await BacklogAsync(service)).ToHandle.ShouldBe(0);
    }

    [Fact]
    public async Task More_messages_than_share_a_transaction_are_all_handled()
    {
        await using var service = await StartAsync();
        var texts = Enumerable.Range(100, 205).Select(number => $"{number}").ToArray();
        await service.ReceiveAsync(texts);

        await service.HandleAllAsync();

        (await service.NotesAsync()).ShouldBe(texts);
    }

    [Fact]
    public async Task A_message_that_never_succeeds_is_set_aside_with_its_error()
    {
        await using var service = await StartAsync(_ => Fail());
        await service.ReceiveAsync("a");

        for (var i = 0; i < InboxProcessor.MaxAttempts + 3; i++)
        {
            await service.HandleAllAsync();
            service.Clock.Advance(TimeSpan.FromHours(1));
        }

        var message = (await service.QueryAsync<SetAside>(
            "SELECT attempts, last_error, given_up_at IS NOT NULL AS given_up FROM messaging.inbox")).ShouldHaveSingleItem();
        message.Attempts.ShouldBe(InboxProcessor.MaxAttempts);
        message.LastError.ShouldContain("The mail server is down.");
        message.GivenUp.ShouldBeTrue();
    }

    /// <summary>For example because the service that sends it has been updated first.</summary>
    [Fact]
    public async Task A_message_that_nobody_here_understands_yet_waits()
    {
        await using var service = await StartAsync();
        await service.InScopeAsync(async services =>
        {
            await services.GetRequiredService<InboxStore>().AddAsync(
                [new(Guid.NewGuid(), "ledger.events.wallet-closed.v1", "{}", service.Clock.GetUtcNow(), null)], Cancellation);
            return true;
        });

        await service.HandleAllAsync();

        (await service.QueryAsync<string>("SELECT last_error FROM messaging.inbox WHERE given_up_at IS NULL"))
            .ShouldHaveSingleItem().ShouldContain("does not know what to do with ledger.events.wallet-closed.v1");
    }

    [Fact]
    public async Task Handled_messages_are_forgotten_after_a_week_and_the_others_never()
    {
        await using var service = await StartAsync(text => text == "bad" ? Fail() : Task.CompletedTask);
        await service.ReceiveAsync("good", "bad");
        await service.HandleAllAsync();

        service.Clock.Advance(InboxStore.Memory);
        await CleanAsync(service);
        (await CountAsync(service)).ShouldBe(2);

        service.Clock.Advance(TimeSpan.FromSeconds(1));
        await CleanAsync(service);
        (await CountAsync(service)).ShouldBe(1);
        (await BacklogAsync(service)).ToHandle.ShouldBe(1);
    }

    [Fact]
    public async Task It_is_measured_how_late_messages_are_and_how_often_they_fail()
    {
        var isBroken = true;
        await using var service = await StartAsync(_ => isBroken ? Fail() : Task.CompletedTask);
        using var delays = new MetricCollector<double>(service.Meters, Telemetry.Name, "mizan.inbox.delay");
        using var failures = new MetricCollector<long>(service.Meters, Telemetry.Name, "mizan.inbox.failures");
        await service.ReceiveAsync("a");

        // Nobody looks for three seconds, and then the first attempt fails. The second is due two seconds later.
        service.Clock.Advance(TimeSpan.FromSeconds(3));
        await service.HandleAllAsync();
        delays.GetMeasurementSnapshot().ShouldBeEmpty();
        failures.GetMeasurementSnapshot().ShouldHaveSingleItem().Tags["mizan.message"].ShouldBe(Note.Name);

        isBroken = false;
        service.Clock.Advance(TimeSpan.FromSeconds(2));
        await service.HandleAllAsync();
        delays.GetMeasurementSnapshot().ShouldHaveSingleItem().Value.ShouldBe(5);
        failures.GetMeasurementSnapshot().Count.ShouldBe(1);
    }

    /// <summary>A message that failed waits on purpose. Only one that nobody has tried shows that the workers are behind.</summary>
    [Fact]
    public async Task What_is_waiting_can_be_told_apart()
    {
        await using var service = await StartAsync(_ => Fail());
        (await BacklogAsync(service)).ShouldBe(new Backlog(0, null, ToHandle: 0, OldestToHandle: null, GivenUp: 0));

        var first = service.Clock.GetUtcNow();
        await service.ReceiveAsync("a");
        service.Clock.Advance(TimeSpan.FromSeconds(1));
        await service.ReceiveAsync("b");
        (await BacklogAsync(service)).ShouldBe(new Backlog(0, null, ToHandle: 2, OldestToHandle: first, GivenUp: 0));

        await service.HandleAllAsync();
        (await BacklogAsync(service)).ShouldBe(new Backlog(0, null, ToHandle: 2, OldestToHandle: null, GivenUp: 0));

        for (var i = 0; i < InboxProcessor.MaxAttempts; i++)
        {
            service.Clock.Advance(TimeSpan.FromHours(1));
            await service.HandleAllAsync();
        }

        (await BacklogAsync(service)).ShouldBe(new Backlog(0, null, ToHandle: 0, OldestToHandle: null, GivenUp: 2));
    }

    private static Task Fail() => Task.FromException(new TimeoutException("The mail server is down."));

    private async Task<ExampleService> StartAsync(Func<string, Task>? whenHandling = null) =>
        await ExampleService.CreateAsync(await server.CreateExampleDatabaseAsync(), whenHandling: whenHandling);

    private static Task<Backlog> BacklogAsync(ExampleService service) => service.InScopeAsync(services =>
        services.GetRequiredService<DbSession>().QuerySingleAsync<Backlog>(
            MessagingSql.Monitoring.GetBacklog, new { }, Cancellation));

    private static Task<bool> CleanAsync(ExampleService service) => service.InScopeAsync(async services =>
    {
        await services.GetRequiredService<InboxStore>().ForgetAsync(Cancellation);
        return true;
    });

    private static async Task<long> CountAsync(ExampleService service) =>
        (await service.QueryAsync<long>("SELECT count(*) FROM messaging.inbox")).Single();

    private sealed record SetAside(int Attempts, string LastError, bool GivenUp);
}
