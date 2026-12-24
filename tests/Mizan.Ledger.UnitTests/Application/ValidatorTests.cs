using FluentValidation;
using Mizan.Ledger.Application.Auth.Register;
using Mizan.Ledger.Application.Payments.TransferMoney;
using Mizan.Ledger.Application.Wallets.OpenWallet;
using Mizan.Ledger.Domain.Wallets;

namespace Mizan.Ledger.UnitTests.Application;

public sealed class ValidatorTests
{
    private static readonly RegisterCommand ValidRegistration = new("ayse@example.com", "Ayşe Yılmaz", "long enough");

    private static readonly TransferMoneyCommand ValidTransfer =
        new(Guid.NewGuid(), WalletNumber.Generate().Value, 10, "Rent", "key");

    [Fact]
    public void Valid_input_passes()
    {
        FailedFields(new RegisterValidator(), ValidRegistration).ShouldBeEmpty();
        FailedFields(new TransferMoneyValidator(), ValidTransfer).ShouldBeEmpty();
        FailedFields(new TransferMoneyValidator(), ValidTransfer with { Description = null }).ShouldBeEmpty();
    }

    [Fact]
    public void Registration_checks_every_field()
    {
        var validator = new RegisterValidator();

        FailedFields(validator, ValidRegistration with { Email = "not an address" }).ShouldBe(["Email"]);
        FailedFields(validator, ValidRegistration with { FullName = " " }).ShouldBe(["FullName"]);
        FailedFields(validator, ValidRegistration with { Password = "too short" }).ShouldBe(["Password"]);
        FailedFields(validator, new RegisterCommand(null!, null!, null!)).ShouldBe(["Email", "FullName", "Password"]);
    }

    [Fact]
    public void Transfer_checks_every_field()
    {
        var validator = new TransferMoneyValidator();

        FailedFields(validator, ValidTransfer with { Amount = 0 }).ShouldBe(["Amount"]);
        FailedFields(validator, ValidTransfer with { Amount = 0.001m }).ShouldBe(["Amount"]);
        FailedFields(validator, ValidTransfer with { Amount = 1_000_000.01m }).ShouldBe(["Amount"]);
        FailedFields(validator, ValidTransfer with { DestinationWalletNumber = "MZ00123" }).ShouldBe(["DestinationWalletNumber"]);
        FailedFields(validator, ValidTransfer with { DestinationWalletNumber = null! }).ShouldBe(["DestinationWalletNumber"]);
        FailedFields(validator, ValidTransfer with { Description = new string('x', 141) }).ShouldBe(["Description"]);
        FailedFields(validator, ValidTransfer with { IdempotencyKey = "" }).ShouldBe(["IdempotencyKey"]);
    }

    [Theory]
    [InlineData("eur", true)]
    [InlineData("BTC", false)]
    public void Only_supported_currencies_can_be_opened(string currency, bool valid) =>
        FailedFields(new OpenWalletValidator(), new OpenWalletCommand(currency)).Count.ShouldBe(valid ? 0 : 1);

    private static List<string> FailedFields<T>(IValidator<T> validator, T instance) =>
        [.. validator.Validate(instance).Errors.Select(failure => failure.PropertyName)];
}
