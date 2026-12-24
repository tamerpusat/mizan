using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>A supported ISO 4217 currency. All of them have two decimal places.</summary>
public sealed record Currency
{
    public static readonly Currency Try = new("TRY");
    public static readonly Currency Usd = new("USD");
    public static readonly Currency Eur = new("EUR");
    public static readonly Currency Gbp = new("GBP");

    private Currency(string code) => Code = code;

    public static IReadOnlyList<Currency> Supported { get; } = [Try, Usd, Eur, Gbp];

    public string Code { get; }

    public static Result<Currency> FromCode(string? code)
    {
        var match = Supported.FirstOrDefault(currency =>
            string.Equals(currency.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));

        return match is null ? MoneyErrors.UnsupportedCurrency : match;
    }

    public override string ToString() => Code;
}
