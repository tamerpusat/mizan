using System.Runtime.InteropServices;
using System.Text.Json;
using PactNet;
using PactNet.Infrastructure.Outputters;
using PactNet.Matchers;
using PactNet.Verifier;

namespace Mizan.Testing;

/// <summary>
/// What a service needs of the messages of another one. The tests of the receiver write it into the folder "contracts",
/// and those of the sender check that its real messages have all of it. So a change that the other side could not live
/// with shows in the tests, although neither of the two has to be running for those of the other.
/// </summary>
/// <param name="receiver">Who writes down what it needs.</param>
/// <param name="sender">Who has to keep to it.</param>
public sealed class Contract(string receiver, string sender)
{
    private const string Folder = "contracts";

    private readonly IMessagePactBuilderV4 _pact = Pact
        .V4(receiver, sender, new PactConfig { PactDir = Path.Combine(FindRepository(), Folder), Outputters = [Output] })
        .WithMessageInteractions();

    /// <summary>Without this, the library would report every use of it to its makers.</summary>
    static Contract()
    {
        const string DoNotTrack = "PACT_DO_NOT_TRACK";

        Environment.SetEnvironmentVariable(DoNotTrack, "true");
        if (!OperatingSystem.IsWindows())
        {
            // Elsewhere, .NET only changes a copy of its own, and the library looks at the original.
            _ = SetOriginal(DoNotTrack, "true", overwrite: 1);
        }
    }

    private static IOutput Output => new TestOutput();

    public static IMatcher Amount(decimal example) => Match.Number(example);

    public static IMatcher Count(int example) => Match.Integer(example);

    public static IMatcher Currency(string example) => Match.Regex(example, "^[A-Z]{3}$");

    public static IMatcher Id(Guid example) => Match.Regex(example.ToString(), "^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$");

    public static IMatcher Text(string example) => Match.Type(example);

    public static IMatcher Time(DateTimeOffset example) =>
        Match.Regex($"{example:O}", @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?(Z|[+-]\d{2}:\d{2})$");

    /// <summary>A list of any length that is not empty, in which everything looks like the example.</summary>
    public static IMatcher ListOf(object example) => Match.MinType(example, 1);

    /// <summary>Writes down what is needed of a message.</summary>
    /// <param name="occasion">When the message is sent.</param>
    /// <param name="messageName">Under which name.</param>
    /// <param name="content">What has to be in it.</param>
    /// <param name="receive">
    /// Gets the name and an example that has just that in it. If the service needed anything else, it could not deal with it.
    /// </param>
    public Task NeedsAsync(string occasion, string messageName, object content, Func<string, string, Task> receive) => _pact
        .ExpectsToReceive(occasion)
        .WithMetadata("name", messageName)
        .WithJsonContent(content)
        .VerifyAsync<JsonElement>(example => receive(messageName, example.GetRawText()));

    /// <summary>Compares what a service sends with what all others have written down.</summary>
    /// <param name="sender">The service.</param>
    /// <param name="messages">What it has sent on each occasion.</param>
    public static void ShouldBeKeptBy(string sender, IReadOnlyDictionary<string, ReceivedMessage> messages)
    {
        using var verifier = new PactVerifier(sender, new PactVerifierConfig { Outputters = [Output] });
        verifier
            .WithMessages(occasions =>
            {
                foreach (var (occasion, message) in messages)
                {
                    occasions.Add(occasion, builder =>
                        builder.WithMetadata(new { name = message.Name }).WithContent(() => message.Content));
                }
            })
            .WithDirectorySource(new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, Folder)))
            .Verify();
    }

    private static string FindRepository()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Mizan.slnx")))
        {
            folder = folder.Parent ?? throw new DirectoryNotFoundException("The tests have to run inside the repository.");
        }

        return folder.FullName;
    }

    [DllImport("libc", EntryPoint = "setenv")]
    private static extern int SetOriginal(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value, int overwrite);

    private sealed class TestOutput : IOutput
    {
        public void WriteLine(string line) => TestContext.Current.TestOutputHelper?.WriteLine(line);
    }
}
