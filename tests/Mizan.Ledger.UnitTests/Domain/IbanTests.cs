using Mizan.Ledger.Domain.Transactions;

namespace Mizan.Ledger.UnitTests.Domain;

public sealed class IbanTests
{
    private const string Turkish = "TR330006100519786457841326";

    /// <summary>The examples from the registry of all IBAN formats.</summary>
    [Theory]
    [InlineData("TR33 0006 1005 1978 6457 8413 26")]
    [InlineData("DE89 3704 0044 0532 0130 00")]
    [InlineData("GB29 NWBK 6016 1331 9268 19")]
    [InlineData("  tr33 0006 1005 1978 6457 8413 26 ")]
    public void It_can_be_typed_the_way_it_is_printed(string typed) =>
        Iban.Parse(typed).Value.Value.ShouldBe(typed.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant());

    [Fact]
    public void Every_single_digit_typo_is_caught()
    {
        for (var position = 2; position < Turkish.Length; position++)
        {
            foreach (var digit in "0123456789".Where(digit => digit != Turkish[position]))
            {
                var typo = Turkish[..position] + digit + Turkish[(position + 1)..];
                Iban.Parse(typo).IsFailure.ShouldBeTrue($"{typo} was accepted in place of {Turkish}");
            }
        }
    }

    /// <summary>One zero too many can leave the check digits right, but no bank in Turkey has such an account.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("TR")]
    [InlineData("33 0006 1005 1978 6457 8413 26")]
    [InlineData("TR3X 0006 1005 1978 6457 8413 26")]
    [InlineData("TR33 0006 1005 1978 6457 8413 2ß")]
    [InlineData("TR33 0006 1005 1978 6457 8413 26\n1")]
    public void Garbage_is_refused(string? input) =>
        Iban.Parse(input).Error.ShouldBe(LedgerErrors.InvalidIban);

    [Fact]
    public void In_Turkey_it_always_has_the_same_length()
    {
        // The check digits are right. But no account in Turkey has a number that is this short.
        const string Short = "TR340006100519786457";

        Iban.Parse(Short).Error.ShouldBe(LedgerErrors.InvalidIban);
        Iban.Parse(Short.Replace("TR34", "DE23", StringComparison.Ordinal)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Its_owner_recognises_it_and_nobody_else_can_do_anything_with_it()
    {
        var iban = Iban.Parse(Turkish).Value;

        iban.Masked.ShouldBe("TR33 … 1326");
        $"{iban}".ShouldBe(iban.Masked);
    }
}
