using System.Globalization;

namespace Mizan.Ledger.Domain;

/// <summary>
/// The check digits of ISO 7064 (mod 97-10), as in an IBAN. They catch a mistyped or a swapped digit before anything is
/// looked up. A number begins with two letters and its two check digits.
/// </summary>
internal static class CheckDigits
{
    public static string For(string letters, string rest) =>
        (98 - Remainder($"{letters}00{rest}")).ToString("00", CultureInfo.InvariantCulture);

    /// <param name="number">Only capital letters and digits.</param>
    public static bool AreRight(string number) => Remainder(number) == 1;

    private static int Remainder(string number)
    {
        var remainder = 0;
        foreach (var character in number[4..] + number[..4])
        {
            // A letter counts as two digits: 10 for an A, and 35 for a Z.
            remainder = char.IsAsciiDigit(character)
                ? ((remainder * 10) + (character - '0')) % 97
                : ((remainder * 100) + (character - 'A' + 10)) % 97;
        }

        return remainder;
    }
}
