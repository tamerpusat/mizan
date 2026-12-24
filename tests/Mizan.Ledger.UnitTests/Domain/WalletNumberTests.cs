using Mizan.Ledger.Domain.Wallets;

namespace Mizan.Ledger.UnitTests.Domain;

public sealed class WalletNumberTests
{
    [Fact]
    public void Generated_numbers_are_valid()
    {
        for (var i = 0; i < 1_000; i++)
        {
            var number = WalletNumber.Generate();

            number.Value.Length.ShouldBe(WalletNumber.Length);
            WalletNumber.Parse(number.Value).Value.ShouldBe(number);
        }
    }

    [Fact]
    public void People_can_type_it_with_spaces_and_in_lower_case()
    {
        var number = WalletNumber.Generate();
        var typed = string.Join(' ', number.Value.Chunk(4).Select(group => new string(group)));

        WalletNumber.Parse($"  {typed.ToLowerInvariant()} ").Value.ShouldBe(number);
    }

    [Fact]
    public void Every_single_digit_typo_is_caught()
    {
        var number = WalletNumber.Generate().Value;

        for (var position = 2; position < number.Length; position++)
        {
            for (var digit = '0'; digit <= '9'; digit++)
            {
                if (digit == number[position])
                {
                    continue;
                }

                var typo = number[..position] + digit + number[(position + 1)..];
                WalletNumber.Parse(typo).IsFailure.ShouldBeTrue($"{typo} was accepted in place of {number}");
            }
        }
    }

    [Fact]
    public void Swapping_two_neighbouring_digits_is_caught()
    {
        var number = WalletNumber.Generate().Value;

        for (var position = 2; position < number.Length - 1; position++)
        {
            if (number[position] == number[position + 1])
            {
                continue;
            }

            var swapped = number[..position] + number[position + 1] + number[position] + number[(position + 2)..];
            WalletNumber.Parse(swapped).IsFailure.ShouldBeTrue($"{swapped} was accepted in place of {number}");
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("MZ")]
    [InlineData("TR12345678901234")]
    [InlineData("MZ1234567890123X")]
    [InlineData("MZ12345678901234567890")]
    public void Garbage_is_refused(string? input) =>
        WalletNumber.Parse(input).Error.ShouldBe(WalletErrors.InvalidNumber);
}
