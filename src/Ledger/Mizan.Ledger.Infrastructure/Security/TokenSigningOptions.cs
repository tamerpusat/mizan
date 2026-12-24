using System.ComponentModel.DataAnnotations;
using Mizan.Hosting.Security;

namespace Mizan.Ledger.Infrastructure.Security;

/// <summary>What only the service that issues the tokens needs to know.</summary>
public sealed class TokenSigningOptions
{
    public const string Section = TokenOptions.Section;

    /// <summary>
    /// A private key for the curve P-256, as PKCS #8 in Base64. The service refuses to start without one:
    /// <code>
    /// openssl genpkey -algorithm EC -pkeyopt ec_paramgen_curve:P-256 |
    ///   openssl pkcs8 -topk8 -nocrypt -outform DER | openssl base64 -A
    /// </code>
    /// </summary>
    [Required]
    public string SigningKey { get; init; } = string.Empty;

    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(1);
}
