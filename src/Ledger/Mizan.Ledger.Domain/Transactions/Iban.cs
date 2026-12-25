using System.Text.RegularExpressions;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>The number of an account at a bank, as in ISO 13616.</summary>
public sealed partial record Iban
{
    private const string Turkey = "TR";
    private const int LengthInTurkey = 26;

    private Iban(string value) => Value = value;

    public string Value { get; }

    /// <summary>
    /// Enough for its owner to recognise it. Nobody needs more than that in a statement, so the ledger does not keep more.
    /// </summary>
    public string Masked => $"{Value[..4]} … {Value[^4..]}";

    /// <summary>Accepts what people type or paste: any casing, with or without spaces.</summary>
    public static Result<Iban> Parse(string? input)
    {
        var value = string.Concat((input ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

        var isValid = Pattern().IsMatch(value)
            && (!value.StartsWith(Turkey, StringComparison.Ordinal) || value.Length == LengthInTurkey)
            && CheckDigits.AreRight(value);

        return isValid ? new Iban(value) : LedgerErrors.InvalidIban;
    }

    public override string ToString() => Masked;

    /// <summary>A country, two check digits, and whatever its banks have agreed on.</summary>
    [GeneratedRegex(@"^[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}\z")]
    private static partial Regex Pattern();
}
