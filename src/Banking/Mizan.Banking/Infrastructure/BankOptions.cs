using System.ComponentModel.DataAnnotations;

namespace Mizan.Banking.Infrastructure;

/// <summary>Where the bank is, and how both sides prove who they are.</summary>
internal sealed class BankOptions
{
    public const string Section = "Bank";

    /// <summary>Where the bank answers questions.</summary>
    [Required]
    public Uri? Address { get; init; }

    /// <summary>Where customers pay.</summary>
    [Required]
    public string PaymentPage { get; init; } = string.Empty;

    /// <summary>Where they come back to afterwards.</summary>
    [Required]
    public string ReturnTo { get; init; } = string.Empty;

    /// <summary>What the bank wants to see from this side with every question.</summary>
    [Required]
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>
    /// What only the bank and this side know. With it, both of them sign what goes through the hands of somebody else.
    /// </summary>
    [Required]
    [MinLength(16)]
    public string Secret { get; init; } = string.Empty;

    /// <summary>How long it takes until no answer counts as none.</summary>
    public TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>How long the bank has to report something on its own, before it is asked.</summary>
    public TimeSpan AskAgainAfter { get; init; } = TimeSpan.FromMinutes(1);
}
