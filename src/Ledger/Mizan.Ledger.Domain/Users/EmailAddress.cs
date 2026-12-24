namespace Mizan.Ledger.Domain.Users;

/// <summary>An email address in its canonical form, so that one person cannot register twice by changing case.</summary>
public sealed record EmailAddress
{
    public EmailAddress(string value) => Value = value.Trim().ToLowerInvariant();

    public string Value { get; }

    public override string ToString() => Value;
}
