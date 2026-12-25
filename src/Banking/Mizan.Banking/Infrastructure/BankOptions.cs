using System.ComponentModel.DataAnnotations;

namespace Mizan.Banking.Infrastructure;

/// <summary>Where the bank is, and how both sides prove who they are.</summary>
internal sealed class BankOptions
{
    public const string Section = "Bank";

    [Required]
    public Uri? Address { get; init; }

    /// <summary>What the bank wants to see from this side.</summary>
    [Required]
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>What only the bank and this side know. With it, the bank signs everything that it reports.</summary>
    [Required]
    [MinLength(16)]
    public string WebhookSecret { get; init; } = string.Empty;

    /// <summary>How long it takes until no answer counts as none.</summary>
    public TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>How long the bank has to report the outcome of a transfer on its own, before it is asked.</summary>
    public TimeSpan AskAgainAfter { get; init; } = TimeSpan.FromMinutes(1);
}
