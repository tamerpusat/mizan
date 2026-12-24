using Mizan.Risk.Domain.Rules;
using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Tests.Domain;

public sealed class RuleTests
{
    private static readonly Thresholds Thresholds = new()
    {
        LargeAmounts = new() { ["TRY"] = 10_000, ["USD"] = 250 },
    };

    private static readonly RuleBook Rules =
        new([new ManySendersRule(Thresholds), new SplittingRule(Thresholds), new PassThroughRule(Thresholds)]);

    private static readonly WalletActivity Nothing = new(
        Guid.NewGuid(),
        "TRY",
        ReceivedInAnHour: 0,
        SentInAnHour: 0,
        ReceivedInADay: 0,
        SendersInADay: 0,
        SentAlmostLargeInADay: 0,
        AlmostLargePaymentsInADay: 0);

    [Theory]
    [InlineData(10_000, 9_000, true)]
    [InlineData(10_000, 8_999, false)]
    [InlineData(9_999, 9_999, false)]
    [InlineData(0, 50_000, false)]
    public void Money_must_not_be_passed_on_at_once(decimal received, decimal sent, bool isSuspicious) =>
        Rules.Check(Nothing with { ReceivedInAnHour = received, SentInAnHour = sent })
            .ShouldBe(isSuspicious ? new Finding(Pattern.PassThrough, IsUrgent: true, received, sent, Count: null) : null);

    [Theory]
    [InlineData(10, 10_000, true)]
    [InlineData(9, 90_000, false)]
    [InlineData(200, 9_999, false)]
    public void Many_people_together_must_not_pay_a_lot(int senders, decimal received, bool isSuspicious) =>
        Rules.Check(Nothing with { SendersInADay = senders, ReceivedInADay = received })
            .ShouldBe(isSuspicious ? new Finding(Pattern.ManySenders, IsUrgent: false, received, Sent: null, senders) : null);

    [Theory]
    [InlineData(3, true)]
    [InlineData(2, false)]
    public void A_large_amount_must_not_be_split(int payments, bool isSuspicious) =>
        Rules.Check(Nothing with { AlmostLargePaymentsInADay = payments, SentAlmostLargeInADay = 28_500 })
            .ShouldBe(isSuspicious ? new Finding(Pattern.Splitting, IsUrgent: false, Received: null, 28_500, payments) : null);

    [Fact]
    public void Nothing_is_suspicious_about_a_quiet_wallet() => Rules.Check(Nothing).ShouldBeNull();

    [Fact]
    public void The_urgent_finding_counts_if_there_are_several() =>
        Rules.Check(Nothing with
        {
            ReceivedInAnHour = 20_000,
            SentInAnHour = 20_000,
            ReceivedInADay = 20_000,
            SendersInADay = 20,
            AlmostLargePaymentsInADay = 5,
        })!.Pattern.ShouldBe(Pattern.PassThrough);

    [Fact]
    public void What_is_a_lot_of_money_depends_on_the_currency()
    {
        var activity = Nothing with { ReceivedInAnHour = 300, SentInAnHour = 300 };

        Rules.Check(activity).ShouldBeNull();
        Rules.Check(activity with { Currency = "USD" }).ShouldNotBeNull();
        Should.Throw<InvalidOperationException>(() => Rules.Check(activity with { Currency = "GBP" }))
            .Message.ShouldContain("GBP");
    }
}
