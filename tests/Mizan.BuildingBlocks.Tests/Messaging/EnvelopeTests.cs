using System.Text;
using System.Text.Json;
using Mizan.Messaging;
using RabbitMQ.Client;

namespace Mizan.BuildingBlocks.Tests.Messaging;

public sealed class EnvelopeTests
{
    private static readonly Message Sent = new(
        Guid.NewGuid(),
        "ledger.events.money-transferred.v1",
        """{"amount":10.50}""",
        new DateTimeOffset(2026, 1, 15, 9, 30, 0, TimeSpan.Zero).AddTicks(1_234_567),
        "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01");

    [Fact]
    public void What_has_been_sent_can_be_read()
    {
        var properties = Envelope.Address(Sent, sender: "ledger");

        properties.Persistent.ShouldBeTrue("or it would be gone when the broker restarts");
        properties.AppId.ShouldBe("ledger");
        properties.ContentType.ShouldBe("application/json");
        Open(properties).ShouldBe(Sent);
    }

    [Fact]
    public void Without_a_trace_it_can_be_read_too()
    {
        Open(Envelope.Address(Sent with { TraceParent = null }, "ledger")).ShouldBe(Sent with { TraceParent = null });
        Open(Envelope.Address(Sent with { TraceParent = "nonsense" }, "ledger")).ShouldBe(Sent with { TraceParent = null });
    }

    [Fact]
    public void What_is_incomplete_is_no_message()
    {
        Open(Changed(properties => properties.MessageId = null)).ShouldBeNull();
        Open(Changed(properties => properties.MessageId = "42")).ShouldBeNull();
        Open(Changed(properties => properties.Headers = null)).ShouldBeNull();
        Open(Changed(properties => properties.Headers!["occurred-at"] = "yesterday"u8.ToArray())).ShouldBeNull();
    }

    /// <summary>PostgreSQL cannot store the last one. If it were let through, the inbox would try it forever.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("money-transferred")]
    [InlineData("ledger.events.money-transferred.v1\n")]
    [InlineData("ledger.events.money\0transferred.v1")]
    public void What_has_no_proper_name_is_no_message(string? name) =>
        Open(Changed(properties => properties.Type = name)).ShouldBeNull();

    [Theory]
    [InlineData("")]
    [InlineData("<amount>10.50</amount>")]
    [InlineData("""{"amount":10.50""")]
    [InlineData("""{"amount":10.50} and more""")]
    public void What_is_not_json_is_no_message(string body) =>
        Open(Envelope.Address(Sent, "ledger"), body).ShouldBeNull();

    [Fact]
    public void The_exchange_is_part_of_the_name() => Sent.Exchange.ShouldBe("ledger.events");

    /// <summary>A sender may add a field at any time, but whoever needs one that is not there must not go on without it.</summary>
    [Fact]
    public void One_field_too_many_is_fine_and_one_too_few_is_an_error()
    {
        Read("""{"text":"hello","color":"blue"}""").Text.ShouldBe("hello");
        Should.Throw<JsonException>(() => Read("""{"color":"blue"}"""));
        Should.Throw<JsonException>(() => Read("""{"text":null}"""));

        static Note Read(string json) => JsonSerializer.Deserialize<Note>(json, Envelope.Json)!;
    }

    private static BasicProperties Changed(Action<BasicProperties> change)
    {
        var properties = Envelope.Address(Sent, "ledger");
        change(properties);
        return properties;
    }

    /// <summary>On the way, texts in headers turn into bytes.</summary>
    private static Message? Open(BasicProperties properties, string? body = null)
    {
        properties.Headers = properties.Headers?.ToDictionary(
            header => header.Key, header => header.Value is string text ? Encoding.UTF8.GetBytes(text) : header.Value);
        return Envelope.Open(properties, Encoding.UTF8.GetBytes(body ?? Sent.Payload));
    }
}
