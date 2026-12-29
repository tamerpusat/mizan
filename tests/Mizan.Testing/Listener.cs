using System.Text.Json;
using Mizan.UseCases.Messaging;

namespace Mizan.Testing;

/// <summary>Another service, as far as the one under test can tell. It hears what is sent to it, and remembers it.</summary>
public sealed class Listener(TestBroker broker, string queue)
{
    private readonly List<ReceivedMessage> _heard = [];

    /// <summary>Waits for the first message of this kind that matches.</summary>
    public async Task<T> HearAsync<T>(Func<T, bool> matches) => (await HearAsWrittenAsync(matches)).Read<T>();

    /// <summary>Whether there was one among everything that it has taken in until now.</summary>
    public bool HasHeard<T>(Func<T, bool> matches) =>
        _heard.Exists(message => message.Name == MessageNameAttribute.Of(typeof(T)) && matches(message.Read<T>()));

    public async Task<ReceivedMessage> HearAsWrittenAsync<T>(Func<T, bool> matches)
    {
        var name = MessageNameAttribute.Of(typeof(T));
        return (await Eventually.GetAsync(
            async () =>
            {
                foreach (var message in await broker.TakeAllAsync(queue))
                {
                    _heard.Add(new ReceivedMessage(
                        message.BasicProperties.Type!, JsonSerializer.Deserialize<JsonElement>(message.Body.Span)));
                }

                return _heard.Find(message => message.Name == name && matches(message.Read<T>()));
            },
            message => message is not null))!;
    }
}

public sealed record ReceivedMessage(string Name, JsonElement Content)
{
    public T Read<T>() => Content.Deserialize<T>(JsonSerializerOptions.Web)!;
}
