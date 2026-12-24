using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Messaging.Monitoring;
using Mizan.Messaging.Outbox;
using Mizan.UseCases.Messaging;
using RabbitMQ.Client;
using MessagingSql = Mizan.Messaging.Sql;

namespace Mizan.BuildingBlocks.Tests.Messaging;

/// <summary>What happens to a message until the broker has it.</summary>
public sealed class OutboxTests(PostgresServer server, BrokerServer brokers)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_message_is_sent_if_its_transaction_is_committed_and_only_then()
    {
        var broker = await brokers.CreateBrokerAsync();
        await using var service = await StartAsync(broker);

        await service.InScopeAsync(async services =>
        {
            await using var transaction = services.GetRequiredService<DbSession>().Begin();
            services.GetRequiredService<IMessageSender>().Send(
                new Note("rolled back"), new MessageContext(Guid.CreateVersion7(), service.Clock.GetUtcNow()));
            await transaction.FlushAsync(Cancellation);
            return true;
        });
        await service.SendAsync("committed");
        await SendAllAsync(service);

        TextsOf(await broker.TakeAllAsync("notifications")).ShouldBe(["committed"]);
        (await WaitingAsync(service)).ShouldBe(0);
    }

    [Fact]
    public async Task A_message_wakes_the_worker_and_one_that_was_taken_back_does_not()
    {
        await using var service = await ExampleService.CreateAsync(await server.CreateExampleDatabaseAsync());
        await service.InScopeAsync(async services =>
        {
            await using var transaction = services.GetRequiredService<DbSession>().Begin();
            services.GetRequiredService<IMessageSender>().Send(
                new Note("rolled back"), new MessageContext(Guid.CreateVersion7(), service.Clock.GetUtcNow()));
            return true;
        });
        (await IsWokenAsync(service)).ShouldBeFalse();

        await service.SendAsync("one", "two");
        (await IsWokenAsync(service)).ShouldBeTrue();
        (await IsWokenAsync(service)).ShouldBeFalse("because once is enough");
    }

    [Fact]
    public async Task More_messages_than_fit_into_one_batch_are_all_sent()
    {
        var broker = await brokers.CreateBrokerAsync();
        await using var service = await StartAsync(broker);
        var texts = Enumerable.Range(100, OutboxRelay.BatchSize + 5).Select(number => $"{number}").ToArray();
        await service.SendAsync(texts);

        await SendAllAsync(service);

        TextsOf(await broker.TakeAllAsync("notifications")).ShouldBe(texts, ignoreOrder: true);
    }

    /// <summary>
    /// That can happen when a new version is there before its queue is. Then there are soon more of them than fit into
    /// a batch.
    /// </summary>
    [Fact]
    public async Task What_no_queue_wants_stays_and_does_not_hold_up_the_others()
    {
        var broker = await brokers.CreateBrokerAsync();
        await using var service = await StartAsync(broker);
        await service.InScopeAsync(async services =>
        {
            await using var transaction = services.GetRequiredService<DbSession>().Begin();
            foreach (var _ in Enumerable.Range(0, OutboxRelay.BatchSize))
            {
                services.GetRequiredService<IMessageSender>().Send(
                    new Unwanted(), new MessageContext(Guid.CreateVersion7(), service.Clock.GetUtcNow()));
            }

            await transaction.CommitAsync(Cancellation);
            return true;
        });
        await service.SendAsync("wanted");

        await SendAllAsync(service);

        TextsOf(await broker.TakeAllAsync("notifications")).ShouldBe(["wanted"]);
        (await service.QueryAsync<string>("SELECT DISTINCT name FROM messaging.outbox")).ShouldBe([Unwanted.Name]);
        (await WaitingAsync(service)).ShouldBe(OutboxRelay.BatchSize);
        service.Complaints.ShouldHaveSingleItem().ShouldContain(Unwanted.Name);

        // Somebody may have made the queue by now.
        await SendAllAsync(service);
        service.Complaints.Count.ShouldBe(1);
        service.Clock.Advance(OutboxRelay.BetweenAttempts + TimeSpan.FromSeconds(1));
        await SendAllAsync(service);
        service.Complaints.Count.ShouldBe(2);
    }

    /// <summary>Several instances of a service do this at the same time.</summary>
    [Fact]
    public async Task A_second_worker_leaves_out_what_the_first_is_sending()
    {
        var broker = await brokers.CreateBrokerAsync();
        await using var service = await StartAsync(broker);
        await service.SendAsync("first");

        await service.InScopeAsync(async services =>
        {
            var session = services.GetRequiredService<DbSession>();
            await using (session.Begin())
            {
                await session.QueryAsync<Guid>(
                    MessagingSql.Outbox.LockNext, new { ReturnedBefore = service.Clock.GetUtcNow(), Limit = 1 }, Cancellation);

                await service.SendAsync("second");
                await SendAllAsync(service).WaitAsync(Patience, Cancellation);
                TextsOf(await broker.TakeAllAsync("notifications")).ShouldBe(["second"]);
            }

            return true;
        });

        // The first one has died before it could send anything.
        await SendAllAsync(service);
        TextsOf(await broker.TakeAllAsync("notifications")).ShouldBe(["first"]);
    }

    [Fact]
    public async Task What_the_broker_has_not_got_yet_is_counted()
    {
        await using var service = await ExampleService.CreateAsync(await server.CreateExampleDatabaseAsync());
        var first = service.Clock.GetUtcNow();
        await service.SendAsync("one");
        service.Clock.Advance(TimeSpan.FromSeconds(1));
        await service.SendAsync("two");

        var backlog = await service.InScopeAsync(services => services.GetRequiredService<DbSession>()
            .QuerySingleAsync<Backlog>(MessagingSql.Monitoring.GetBacklog, new { }, Cancellation));

        backlog.ShouldBe(new Backlog(ToSend: 2, OldestToSend: first, 0, null, 0));
    }

    private async Task<ExampleService> StartAsync(TestBroker broker) => await ExampleService.CreateAsync(
        await server.CreateExampleDatabaseAsync(), broker.ConnectionStringFor("ledger"), name: "ledger");

    /// <summary>Does what the worker does otherwise.</summary>
    private static Task<bool> SendAllAsync(ExampleService service) => service.InScopeAsync(async services =>
    {
        await using var connection = await services.GetRequiredService<Mizan.Messaging.Broker>().ConnectAsync("test", Cancellation);
        await using var channel = await connection.CreateChannelAsync(OutboxWorker.WithConfirms, Cancellation);
        while (await services.GetRequiredService<OutboxRelay>().SendBatchAsync(channel, Cancellation))
        {
        }

        return true;
    });

    private static Task<bool> IsWokenAsync(ExampleService service) => service.InScopeAsync(services =>
        services.GetRequiredService<OutboxSignal>().WaitAsync(TimeSpan.Zero, Cancellation));

    private static async Task<long> WaitingAsync(ExampleService service) =>
        (await service.QueryAsync<long>("SELECT count(*) FROM messaging.outbox")).Single();

    private static IEnumerable<string> TextsOf(IEnumerable<BasicGetResult> messages) => messages.Select(message =>
        System.Text.Json.JsonSerializer.Deserialize<Note>(message.Body.Span, Mizan.Messaging.Envelope.Json)!.Text);

    [MessageName(Name)]
    private sealed record Unwanted
    {
        public const string Name = "ledger.events.something-else.v1";
    }
}
