using System.Globalization;
using System.Security.Cryptography;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Wallets;

/// <summary>
/// The number customers give each other to receive money: "MZ", two check digits, twelve digits.
/// The check digits are calculated the way an IBAN's are (ISO 7064, mod 97-10), so a mistyped or
/// swapped digit is caught before anything is looked up.
/// </summary>
public sealed record WalletNumber
{
    public const int Length = 16;

    private const string Prefix = "MZ";
    private const string PrefixAsDigits = "2235"; // M = 22, Z = 35
    private const int BodyLength = 12;

    private WalletNumber(string value) => Value = value;

    public string Value { get; }

    public static WalletNumber Generate()
    {
        var body = RandomNumberGenerator.GetString("0123456789", BodyLength);
        var checkDigits = 98 - Mod97(body + PrefixAsDigits + "00");
        return new WalletNumber(string.Create(CultureInfo.InvariantCulture, $"{Prefix}{checkDigits:00}{body}"));
    }

    /// <summary>Accepts what people type or paste: any casing, with or without spaces.</summary>
    public static Result<WalletNumber> Parse(string? input)
    {
        var value = string.Concat((input ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

        var isValid = value.Length == Length
            && value.StartsWith(Prefix, StringComparison.Ordinal)
            && value.AsSpan(Prefix.Length).IndexOfAnyExceptInRange('0', '9') < 0
            && Mod97(value[4..] + PrefixAsDigits + value[2..4]) == 1;

        return isValid ? new WalletNumber(value) : WalletErrors.InvalidNumber;
    }

    public override string ToString() => Value;

    private static int Mod97(string digits) =>
        digits.Aggregate(0, (remainder, digit) => ((remainder * 10) + (digit - '0')) % 97);
}
