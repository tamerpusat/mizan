using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using RabbitMQ.Client;

namespace Mizan.Messaging;

/// <summary>What is written on the outside of a message, and in which form its content is.</summary>
internal static partial class Envelope
{
    /// <summary>
    /// More fields than a receiver knows are fine, and one that it needs and does not get is an error. Without that,
    /// it would go on with a zero or with nothing, and never notice.
    /// </summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private const string OccurredAt = "occurred-at";
    private const string TraceParent = "traceparent";

    public static BasicProperties Address(Message message, string sender)
    {
        var headers = new Dictionary<string, object?>
        {
            [OccurredAt] = message.OccurredAt.ToString("O", CultureInfo.InvariantCulture),
        };
        if (message.TraceParent is not null)
        {
            headers[TraceParent] = message.TraceParent;
        }

        return new BasicProperties
        {
            MessageId = message.Id.ToString(),
            Type = message.Name,
            AppId = sender,
            ContentType = "application/json",
            Persistent = true,
            Headers = headers,
        };
    }

    /// <returns>
    /// Null if somebody has sent something that is no message in this sense. Everything else can also be stored.
    /// </returns>
    public static Message? Open(IReadOnlyBasicProperties properties, ReadOnlySpan<byte> body)
    {
        if (!Guid.TryParse(properties.MessageId, out var id)
            || !NamePattern().IsMatch(properties.Type ?? string.Empty)
            || !DateTimeOffset.TryParse(
                Header(properties, OccurredAt), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var occurredAt)
            || !IsJson(body))
        {
            return null;
        }

        var traceParent = Header(properties, TraceParent);
        return new Message(
            id,
            properties.Type!,
            Encoding.UTF8.GetString(body),
            occurredAt.ToUniversalTime(),
            ActivityContext.TryParse(traceParent, null, out _) ? traceParent : null);
    }

    /// <summary>For example "ledger.events.money-transferred.v1".</summary>
    [GeneratedRegex(@"^[a-z-]+\.[a-z-]+\.[a-z-]+\.v[0-9]+\z")]
    public static partial Regex NamePattern();

    private static string? Header(IReadOnlyBasicProperties properties, string name) =>
        properties.Headers?.TryGetValue(name, out var value) == true && value is byte[] text
            ? Encoding.UTF8.GetString(text)
            : null;

    private static bool IsJson(ReadOnlySpan<byte> body)
    {
        var reader = new Utf8JsonReader(body);
        try
        {
            while (reader.Read())
            {
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
