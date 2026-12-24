using System.ComponentModel.DataAnnotations;

namespace Mizan.Hosting.Security;

/// <summary>Which tokens a service accepts.</summary>
public sealed class TokenOptions
{
    public const string Section = "Tokens";

    [Required]
    public string Issuer { get; init; } = "mizan";

    [Required]
    public string Audience { get; init; } = "mizan";

    /// <summary>
    /// Where the issuer says which keys it signs with. Services that only check tokens never see a private key,
    /// so none of them could issue one.
    /// </summary>
    public string? MetadataAddress { get; init; }

    public bool RequireHttpsMetadata { get; init; } = true;
}
