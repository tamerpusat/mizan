using System.ComponentModel.DataAnnotations;

namespace Mizan.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; init; } = "mizan";

    [Required]
    public string Audience { get; init; } = "mizan";

    /// <summary>HMAC-SHA256 needs a key of at least 256 bits. The application refuses to start without one.</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(1);
}
