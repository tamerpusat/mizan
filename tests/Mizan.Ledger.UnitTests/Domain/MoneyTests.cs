using Mizan.Ledger.Domain.Transactions;

namespace Mizan.Ledger.UnitTests.Domain;

public sealed class MoneyTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void User_input_must_be_positive(decimal amount) =>
        Money.CreatePositive(amount, Currency.Try).Error.ShouldBe(MoneyErrors.NotPositive);

    [Fact]
    public void User_input_with_three_decimals_is_refused_instead_of_rounded() =>
        Money.CreatePositive(10.005m, Currency.Try).Error.ShouldBe(MoneyErrors.TooManyDecimals);

    [Fact]
    public void Trailing_zeros_do_not_count_as_decimals() =>
        Money.CreatePositive(10.5000m, Currency.Try).Value.Amount.ShouldBe(10.5m);

    [Theory]
    [InlineData("5")]
    [InlineData("5.0")]
    [InlineData("5.00")]
    public void Amounts_always_carry_two_decimals(string input)
    {
        var amount = decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture);

        Money.Of(amount, Currency.Try).Amount.ToString(System.Globalization.CultureInfo.InvariantCulture).ShouldBe("5.00");
    }

    [Fact]
    public void Adding_ten_cents_ten_times_gives_exactly_one()
    {
        var sum = Enumerable.Repeat(Money.Of(0.10m, Currency.Eur), 10).Aggregate((left, right) => left + right);

        sum.ShouldBe(Money.Of(1m, Currency.Eur));
    }

    [Fact]
    public void Different_currencies_cannot_be_combined()
    {
        var lira = Money.Of(1, Currency.Try);
        var dollar = Money.Of(1, Currency.Usd);

        Should.Throw<InvalidOperationException>(() => lira + dollar);
        Should.Throw<InvalidOperationException>(() => lira > dollar);
    }

    [Theory]
    [InlineData("try")]
    [InlineData(" TRY ")]
    public void Currency_codes_are_case_and_space_insensitive(string code) =>
        Currency.FromCode(code).Value.ShouldBe(Currency.Try);

    [Theory]
    [InlineData("XXX")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_currencies_are_refused(string? code) =>
        Currency.FromCode(code).Error.ShouldBe(MoneyErrors.UnsupportedCurrency);
}
