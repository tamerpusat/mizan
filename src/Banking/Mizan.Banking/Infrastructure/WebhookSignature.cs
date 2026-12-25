using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;

namespace Mizan.Banking.Infrastructure;

/// <summary>
/// Anybody can send something to an address on the internet and say that they are the bank. Only the bank knows the
/// secret with which it signs: the time, a dot, and every single byte of what it says.
/// </summary>
internal sealed class WebhookSignature(IOptions<BankOptions> options, TimeProvider clock)
{
    public const string Header = "Bank-Signature";

    /// <summary>Whoever has overheard a report cannot send it again next week.</summary>
    private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    /// <param name="header">For example "t=1767225600,v1=5257a869…".</param>
    /// <param name="body">What was signed, exactly as it has arrived.</param>
    public bool IsGenuine(string? header, byte[] body)
    {
        var parts = (header ?? string.Empty).Split(',')
            .Select(part => part.Split('=', 2))
            .Where(pair => pair.Length == 2)
            .ToLookup(pair => pair[0], pair => pair[1]);

        if (!long.TryParse(parts["t"].FirstOrDefault(), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || Math.Abs(clock.GetUtcNow().ToUnixTimeSeconds() - seconds) > Tolerance.TotalSeconds)
        {
            return false;
        }

        byte[] signed = [.. Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{seconds}.")), .. body];
        var expected = Signature.Of(signed, options.Value.Secret);
        return parts["v1"].Any(signature => Signature.IsSame(signature, expected));
    }
}
