using System.Security.Cryptography;
using System.Text;

namespace Mizan.Banking.Infrastructure;

/// <summary>Proves that something comes from somebody who knows the secret, and that nobody has changed it on the way.</summary>
internal static class Signature
{
    public static string Of(string text, string secret) => Of(Encoding.UTF8.GetBytes(text), secret);

    public static string Of(ReadOnlySpan<byte> content, string secret) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), content));

    /// <summary>
    /// Takes as long for a signature that is almost right as for any other. Otherwise the time would give it away, one
    /// character after the other.
    /// </summary>
    public static bool IsSame(string signature, string expected) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(signature), Encoding.UTF8.GetBytes(expected));
}
