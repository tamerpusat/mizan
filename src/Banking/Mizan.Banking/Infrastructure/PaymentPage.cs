using System.Globalization;
using Microsoft.Extensions.Options;
using Mizan.Banking.Application.TopUps;
using Mizan.Banking.Domain.TopUps;

namespace Mizan.Banking.Infrastructure;

internal sealed class PaymentPage(IOptions<BankOptions> options) : IPaymentPage
{
    public string AddressFor(TopUp topUp)
    {
        var order = QueryString.Create(new Dictionary<string, string?>
        {
            ["reference"] = topUp.Id.ToString(),
            ["amount"] = topUp.Amount.Amount.ToString(CultureInfo.InvariantCulture),
            ["currency"] = topUp.Amount.Currency.Code,
            ["expires"] = topUp.PayUntil.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ["return"] = $"{options.Value.ReturnTo}?topUp={topUp.Id}",
        }).Value![1..];

        return $"{options.Value.PaymentPage}?{order}&signature={Signature.Of(order, options.Value.Secret)}";
    }
}
