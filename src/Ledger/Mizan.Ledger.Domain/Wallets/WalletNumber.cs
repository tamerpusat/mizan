using System.Security.Cryptography;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Wallets;

/// <summary>
/// The number customers give each other to receive money: "MZ", two check digits, twelve digits.
/// </summary>
public sealed record WalletNumber
{
    public const int Length = 16;

    private const string Prefix = "MZ";
    private const int BodyLength = 12;

    private WalletNumber(string value) => Value = value;

    public string Value { get; }

    public static WalletNumber Generate()
    {
        var body = RandomNumberGenerator.GetString("0123456789", BodyLength);
        return new WalletNumber(Prefix + CheckDigits.For(Prefix, body) + body);
    }

    /// <summary>Accepts what people type or paste: any casing, with or without spaces.</summary>
    public static Result<WalletNumber> Parse(string? input)
    {
        var value = string.Concat((input ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

        var isValid = value.Length == Length
            && value.StartsWith(Prefix, StringComparison.Ordinal)
            && value.AsSpan(Prefix.Length).IndexOfAnyExceptInRange('0', '9') < 0
            && CheckDigits.AreRight(value);

        return isValid ? new WalletNumber(value) : WalletErrors.InvalidNumber;
    }

    public override string ToString() => Value;
}
