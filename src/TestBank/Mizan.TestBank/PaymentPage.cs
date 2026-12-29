using System.Globalization;
using System.Text.Encodings.Web;

namespace Mizan.TestBank;

/// <summary>Where customers pay. It looks like nothing else here, so that nobody takes it for a part of the application.</summary>
public static class PaymentPage
{
    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["tr"] = new()
        {
            ["bank"] = "Deneme Bankası",
            ["warning"] = "Burası gerçek bir banka değil. Hiçbir hesaptan para çekilmez.",
            ["title"] = "Ödemeyi onaylayın",
            ["to"] = "Alıcı",
            ["amount"] = "Tutar",
            ["habit"] = "Denemek için: banka ne yapsın?",
            ["Reliable"] = "Her şey yolunda gitsin",
            ["Closed"] = "Ödemeyi reddetsin",
            ["LosesReport"] = "Ödendiğini bildirmeyi unutsun",
            ["ReportsTwice"] = "Ödendiğini iki kez bildirsin",
            ["KeepsSilent"] = "Ödendiğini sorulsa da söylemesin",
            ["OnlyPromises"] = "Ödendi desin ama para gelmesin",
            ["pay"] = "Öde",
            ["cancel"] = "Vazgeç",
            ["invalid"] = "Bu ödeme bağlantısı geçerli değil",
            ["invalidHint"] = "Süresi dolmuş ya da değiştirilmiş olabilir. Geri dönüp yeniden başlayın.",
        },
        ["en"] = new()
        {
            ["bank"] = "Test Bank",
            ["warning"] = "This is not a real bank. No account is charged.",
            ["title"] = "Confirm your payment",
            ["to"] = "Pay to",
            ["amount"] = "Amount",
            ["habit"] = "To try things out: what should the bank do?",
            ["Reliable"] = "Everything as usual",
            ["Closed"] = "Decline the payment",
            ["LosesReport"] = "Forget to report that it is paid",
            ["ReportsTwice"] = "Report twice that it is paid",
            ["KeepsSilent"] = "Not say that it is paid, not even when asked",
            ["OnlyPromises"] = "Say that it is paid, without having the money",
            ["pay"] = "Pay",
            ["cancel"] = "Cancel",
            ["invalid"] = "This payment link is not valid",
            ["invalidHint"] = "It may be too old, or somebody has changed it. Go back and start again.",
        },
    };

    private static readonly Habit[] Choices =
        [Habit.Reliable, Habit.Closed, Habit.LosesReport, Habit.ReportsTwice, Habit.KeepsSilent, Habit.OnlyPromises];

    public static string For(PaymentRequest request, string? language) => Page(language, text => $"""
        <h1>{text["title"]}</h1>
        <dl>
          <dt>{text["to"]}</dt><dd>Mizan</dd>
          <dt>{text["amount"]}</dt><dd data-testid="payment-amount">{Format(request, language)}</dd>
        </dl>
        <form method="post">
          <label for="habit">{text["habit"]}</label>
          <select id="habit" name="habit" data-testid="payment-habit">
            {string.Concat(Choices.Select(habit => $"<option value=\"{habit}\">{text[habit.ToString()]}</option>"))}
          </select>
          <button name="decision" value="pay" data-testid="payment-pay">{text["pay"]}</button>
          <button name="decision" value="cancel" class="quiet" data-testid="payment-cancel">{text["cancel"]}</button>
        </form>
        """);

    public static string ForInvalidLink(string? language) => Page(language, text => $"""
        <h1>{text["invalid"]}</h1>
        <p>{text["invalidHint"]}</p>
        """);

    private static string Page(string? language, Func<Dictionary<string, string>, string> content)
    {
        var text = Texts[LanguageOf(language)];
        return $"""
            <!DOCTYPE html>
            <html lang="{LanguageOf(language)}">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>{text["bank"]}</title>
              <link rel="stylesheet" href="bank.css">
            </head>
            <body>
              <header><p class="bank">{text["bank"]}</p><p>{text["warning"]}</p></header>
              <main>{content(text)}</main>
            </body>
            </html>
            """;
    }

    private static string LanguageOf(string? wanted) => wanted is not null && Texts.ContainsKey(wanted) ? wanted : "tr";

    /// <summary>In Turkish, the comma and the dot have changed places.</summary>
    private static string Format(PaymentRequest request, string? language)
    {
        var amount = request.Amount.ToString("#,##0.00", CultureInfo.InvariantCulture);
        if (LanguageOf(language) == "tr")
        {
            amount = string.Concat(amount.Select(character => character switch { ',' => '.', '.' => ',', _ => character }));
        }

        return $"{amount} {HtmlEncoder.Default.Encode(request.Currency)}";
    }
}
