using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Mizan.TestBank;

/// <param name="Status">"open", "succeeded" or "failed".</param>
/// <param name="Reason">Why it has failed, in one of the codes of ISO 20022.</param>
public sealed record Payment(Guid Reference, string Status, string? Reason = null);

/// <summary>What somebody has to pay. It comes with the link, and is signed by whoever gets the money.</summary>
/// <param name="Expires">After that, nobody can pay any more.</param>
/// <param name="Return">Where the customer goes afterwards.</param>
public sealed record PaymentRequest(Guid Reference, decimal Amount, string Currency, DateTimeOffset Expires, string Return)
{
    private const string SignatureMark = "&signature=";

    /// <returns>Null if somebody has changed the link, or has made it up.</returns>
    public static PaymentRequest? Read(string? query, string secret)
    {
        query ??= string.Empty;
        var end = query.IndexOf(SignatureMark, StringComparison.Ordinal);
        if (end < 1)
        {
            return null;
        }

        var signed = query[1..end];
        var values = QueryHelpers.ParseQuery(query);
        if (values["signature"] != Signature.Of(Encoding.UTF8.GetBytes(signed), secret))
        {
            return null;
        }

        return new PaymentRequest(
            Guid.Parse(values["reference"]!),
            decimal.Parse(values["amount"]!, CultureInfo.InvariantCulture),
            values["currency"]!,
            DateTimeOffset.FromUnixTimeSeconds(long.Parse(values["expires"]!, CultureInfo.InvariantCulture)),
            values["return"]!);
    }
}
