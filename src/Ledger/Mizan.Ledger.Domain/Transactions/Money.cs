using System.Globalization;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

/// <summary>
/// An exact amount in one currency. Negative values are legal: a ledger entry that takes money out
/// of an account is a negative amount.
/// </summary>
public sealed record Money
{
    public const int DecimalPlaces = 2;

    private Money(decimal amount, Currency currency)
    {
        // Adding 0.00 fixes the scale, so that 5, 5.0 and 5.00 all print as 5.00.
        Amount = amount + 0.00m;
        Currency = currency;
    }

    public decimal Amount { get; }

    public Currency Currency { get; }

    public static Money Zero(Currency currency) => new(0m, currency);

    /// <summary>For amounts that are already known to be valid, such as those read from storage.</summary>
    /// <exception cref="ArgumentException">The amount has more than two decimal places.</exception>
    public static Money Of(decimal amount, Currency currency) => HasValidScale(amount)
        ? new Money(amount, currency)
        : throw new ArgumentException($"{amount} has more than {DecimalPlaces} decimal places.", nameof(amount));

    /// <summary>For amounts that a user typed in.</summary>
    public static Result<Money> CreatePositive(decimal amount, Currency currency)
    {
        if (amount <= 0)
        {
            return MoneyErrors.NotPositive;
        }

        return HasValidScale(amount) ? new Money(amount, currency) : MoneyErrors.TooManyDecimals;
    }

    public static Money operator +(Money left, Money right) =>
        new(left.Amount + SameCurrency(left, right).Amount, left.Currency);

    public static Money operator -(Money left, Money right) =>
        new(left.Amount - SameCurrency(left, right).Amount, left.Currency);

    public static Money operator -(Money value) => new(-value.Amount, value.Currency);

    public static bool operator >(Money left, Money right) => left.Amount > SameCurrency(left, right).Amount;

    public static bool operator <(Money left, Money right) => right > left;

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Amount:#,##0.00} {Currency.Code}");

    private static bool HasValidScale(decimal amount) => decimal.Round(amount, DecimalPlaces) == amount;

    private static Money SameCurrency(Money left, Money right) => left.Currency == right.Currency
        ? right
        : throw new InvalidOperationException($"Cannot combine {left.Currency} with {right.Currency}.");
}
