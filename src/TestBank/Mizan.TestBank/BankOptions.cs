namespace Mizan.TestBank;

public sealed class BankOptions
{
    public const string Section = "Bank";

    /// <summary>What a customer of the bank has to show.</summary>
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>With this, the bank signs everything that it reports.</summary>
    public string WebhookSecret { get; init; } = string.Empty;

    /// <summary>Where the customer wants to hear what has happened.</summary>
    public Uri? ReportTo { get; init; }

    /// <summary>How long the bank needs for a transfer.</summary>
    public TimeSpan TimeToPay { get; init; } = TimeSpan.FromSeconds(1);
}
