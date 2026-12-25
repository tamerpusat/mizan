using Microsoft.Extensions.Options;
using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Infrastructure;

namespace Mizan.Banking.Tests.Infrastructure;

public sealed class PaymentPageTests
{
    /// <summary>
    /// The signature was not made by any code in here:
    /// printf '%s' 'reference=0198c5a0-…&amp;amount=250.75&amp;…' | openssl dgst -sha256 -hmac 'secret of the tests'
    /// </summary>
    [Fact]
    public void Everything_that_the_bank_has_to_know_is_in_the_address_and_signed()
    {
        var topUp = TopUp.Restore(
            new("0198c5a0-0000-7000-8000-000000000001"),
            walletId: Guid.NewGuid(),
            ownerId: Guid.NewGuid(),
            Money.Of(250.75m, Currency.Try),
            startedAt: DateTimeOffset.FromUnixTimeSeconds(1767225600),
            TopUpStatus.Started,
            nextStepAt: null,
            finishedAt: null);
        var page = new PaymentPage(Options.Create(new BankOptions
        {
            PaymentPage = "https://bank.test/pay",
            ReturnTo = "/",
            Secret = "secret of the tests",
        }));

        page.AddressFor(topUp).ShouldBe(
            "https://bank.test/pay?reference=0198c5a0-0000-7000-8000-000000000001&amount=250.75&currency=TRY&expires=1767227400"
            + "&return=%2F%3FtopUp%3D0198c5a0-0000-7000-8000-000000000001"
            + "&signature=5878ca2caa387e46b8945423665171a27716b6389a4c05069c96a90602670dab");
    }
}
