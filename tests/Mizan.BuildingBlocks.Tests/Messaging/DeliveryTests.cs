using System.Diagnostics;
using Mizan.Messaging;
using Mizan.UseCases.Diagnostics;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Mizan.BuildingBlocks.Tests.Messaging;

/// <summary>The whole way from one service to another, with everything that runs in the background.</summary>
public sealed class DeliveryTests(PostgresServer server, BrokerServer brokers)
{
    [Fact]
    public async Task What_one_service_sends_the_other_handles()
    {
        var broker = await brokers.CreateBrokerAsync();
        await using var sender = await StartAsync("ledger", broker.ConnectionStringFor("ledger"));
        await using var receiver = await StartAsync("notifications", broker.ConnectionStringFor("notifications"));

        await sender.SendAsync("hello");

        await ShouldArriveAsync(receiver, "hello");
    }

    [Fact]
    public async Task What_is_sent_while_the_broker_is_away_arrives_later()
    {
        var broker = await brokers.CreateBrokerAsync();
        using var cable = new Cable(broker.Host, broker.Port);
        var beyondTheCable = broker with { Host = "localhost", Port = cable.Port };
        await using var sender = await StartAsync("ledger", beyondTheCable.ConnectionStringFor("ledger"));
        await using var receiver = await StartAsync("notifications", beyondTheCable.ConnectionStringFor("notifications"));
        await sender.SendAsync("before");
        await ShouldArriveAsync(receiver, "before");

        cable.Cut();
        await sender.SendAsync("meanwhile");
        await Task.Delay(TimeSpan.FromSeconds(1.5), TestContext.Current.CancellationToken);
        (await receiver.NotesAsync()).ShouldBe(["before"]);

        cable.Mend();
        await ShouldArriveAsync(receiver, "before", "meanwhile");
    }

    [Fact]
    public async Task What_arrives_while_the_database_is_away_waits()
    {
        var broker = await brokers.CreateBrokerAsync();
        var database = new NpgsqlConnectionStringBuilder(await server.CreateExampleDatabaseAsync());
        using var cable = new Cable(database.Host!, database.Port);
        (database.Host, database.Port) = ("localhost", cable.Port);
        await using var receiver = await ExampleService.CreateAsync(
            database.ConnectionString, broker.ConnectionStringFor("notifications"));
        await receiver.StartWorkersAsync();

        cable.Cut();
        await PutAsync(broker, "meanwhile", Guid.NewGuid());
        await Task.Delay(TimeSpan.FromSeconds(1.5), TestContext.Current.CancellationToken);
        cable.Mend();

        await ShouldArriveAsync(receiver, "meanwhile");
        (await broker.TakeAllAsync("dead-letters")).ShouldBeEmpty();
    }

    [Fact]
    public async Task What_is_delivered_twice_is_handled_once()
    {
        var broker = await brokers.CreateBrokerAsync();
        await using var receiver = await StartAsync("notifications", broker.ConnectionStringFor("notifications"));
        var id = Guid.NewGuid();
        await PutAsync(broker, "again and again", id);
        await ShouldArriveAsync(receiver, "again and again");

        await PutAsync(broker, "again and again", id);
        await PutAsync(broker, "something else", Guid.NewGuid());

        await ShouldArriveAsync(receiver, "again and again", "something else");
    }

    /// <summary>
    /// Whoever breaks into one service has its password for the broker. It should be good for nothing but what this service
    /// has to say. An order to give money back, for example, can only come from the one that talks to the bank.
    /// </summary>
    [Theory]
    [InlineData("risk", "ledger.commands.freeze-wallet.v1", true)]
    [InlineData("risk", "ledger.commands.return-withdrawal.v1", false)]
    [InlineData("risk", "ledger.events.money-deposited.v1", false)]
    [InlineData("banking", "ledger.commands.return-withdrawal.v1", true)]
    [InlineData("banking", "ledger.commands.unfreeze-wallet.v1", false)]
    [InlineData("notifications", "ledger.commands.freeze-wallet.v1", false)]
    public async Task Nobody_can_speak_in_the_name_of_another_service(string service, string message, bool isAllowed)
    {
        var broker = await brokers.CreateBrokerAsync();
        await using var connection = await new ConnectionFactory { Uri = new Uri(broker.ConnectionStringFor(service)) }
            .CreateConnectionAsync(TestContext.Current.CancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            TestContext.Current.CancellationToken);

        async Task SendAsync() => await channel.BasicPublishAsync(
            string.Join('.', message.Split('.')[..2]), message, mandatory: true, "{}"u8.ToArray(), TestContext.Current.CancellationToken);

        if (isAllowed)
        {
            await SendAsync();
            (await broker.TakeAllAsync("ledger")).Count.ShouldBe(1);
        }
        else
        {
            (await Should.ThrowAsync<AlreadyClosedException>(SendAsync)).ShutdownReason.ShouldNotBeNull()
                .ReplyText.ShouldStartWith("ACCESS_REFUSED");
            (await broker.TakeAllAsync("ledger")).ShouldBeEmpty();
        }
    }

    /// <summary>The queue "dead-letters" is where a person can look at it.</summary>
    [Fact]
    public async Task What_nobody_can_read_is_put_aside_and_does_not_hold_up_the_others()
    {
        var broker = await brokers.CreateBrokerAsync();
        await PutAsync(broker, "before", Guid.NewGuid());
        await broker.PutAsync("notifications", new BasicProperties { Persistent = true }, "What is this?");
        await using var receiver = await StartAsync("notifications", broker.ConnectionStringFor("notifications"));
        await ShouldArriveAsync(receiver, "before");

        await PutAsync(broker, "after", Guid.NewGuid());
        await ShouldArriveAsync(receiver, "after", "before");

        var unreadable = await Eventually.GetAsync(() => broker.TakeAllAsync("dead-letters"), messages => messages.Count > 0);
        System.Text.Encoding.UTF8.GetString(unreadable.ShouldHaveSingleItem().Body.Span).ShouldBe("What is this?");
        receiver.Complaints.ShouldHaveSingleItem("because it was not even interrupted").ShouldContain("dead-letters");
    }

    /// <summary>
    /// An instance that is stopped has often received more than it could store. That happens with every new version, so
    /// it must not count as a failure: after twenty of those, the broker would put the message aside.
    /// </summary>
    [Fact]
    public async Task An_instance_that_stops_gives_back_what_it_has_not_stored()
    {
        var broker = await brokers.CreateBrokerAsync();
        var database = new NpgsqlConnectionStringBuilder(await server.CreateExampleDatabaseAsync());
        using var cable = new Cable(database.Host!, database.Port);
        (database.Host, database.Port) = ("localhost", cable.Port);
        await using (var receiver = await ExampleService.CreateAsync(
            database.ConnectionString, broker.ConnectionStringFor("notifications")))
        {
            await receiver.StartWorkersAsync();
            cable.Cut();
            await PutAsync(broker, "not stored", Guid.NewGuid());
            await Task.Delay(TimeSpan.FromSeconds(0.5), TestContext.Current.CancellationToken);
            (await broker.TakeAllAsync("notifications")).ShouldBeEmpty("because the instance has it");
        }

        var returned = (await broker.TakeAllAsync("notifications")).ShouldHaveSingleItem();
        returned.Redelivered.ShouldBeTrue();
        returned.BasicProperties.Headers.ShouldNotBeNull().Keys.ShouldNotContain("x-delivery-count");
    }

    [Fact]
    public async Task A_trace_goes_on_in_the_service_that_receives_the_message()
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
        var broker = await brokers.CreateBrokerAsync();
        await using var sender = await StartAsync("ledger", broker.ConnectionStringFor("ledger"));
        await using var receiver = await StartAsync("notifications", broker.ConnectionStringFor("notifications"));

        ActivityTraceId trace;
        ActivitySpanId request;
        using (var activity = new Activity("request").Start())
        {
            (trace, request) = (activity.TraceId, activity.SpanId);
            await sender.SendAsync("hello");
        }

        await ShouldArriveAsync(receiver, "hello");

        var way = await Eventually.GetAsync(() => Task.FromResult(SpansOf(trace)), found => found.Count == 2);
        way.Select(span => span.OperationName).ShouldBe([$"send {Note.Name}", $"process {Note.Name}"]);
        way[0].ParentSpanId.ShouldBe(request);
        way[1].ParentSpanId.ShouldBe(way[0].SpanId);

        List<Activity> SpansOf(ActivityTraceId id)
        {
            lock (spans)
            {
                return [.. spans.Where(span => span.TraceId == id).OrderBy(span => span.StartTimeUtc)];
            }
        }
    }

    private async Task<ExampleService> StartAsync(string name, string broker)
    {
        var service = await ExampleService.CreateAsync(await server.CreateExampleDatabaseAsync(), broker, name);
        await service.StartWorkersAsync();
        return service;
    }

    private static Task PutAsync(TestBroker broker, string text, Guid id) => broker.PutAsync(
        "notifications",
        Envelope.Address(new Message(id, Note.Name, string.Empty, DateTimeOffset.UnixEpoch, null), "test"),
        $$"""{"text":"{{text}}"}""");

    private static async Task ShouldArriveAsync(ExampleService receiver, params string[] texts) =>
        (await Eventually.GetAsync(receiver.NotesAsync, notes => notes.Count >= texts.Length)).ShouldBe(texts);
}
