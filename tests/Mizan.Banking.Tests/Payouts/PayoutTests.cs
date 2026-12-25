using System.Diagnostics;
using Mizan.Banking.Application.Messages;
using Mizan.UseCases.Diagnostics;
using static Mizan.Testing.Contract;

namespace Mizan.Banking.Tests.Payouts;

/// <summary>From the withdrawal in the ledger to the bank, and back again.</summary>
public sealed class PayoutTests(BankingApi api, FakeBank bank) : IClassFixture<BankingApi>
{
    private const string Iban = "TR330006100519786457841326";

    private static readonly Guid Withdrawal = new("71d4a000-0000-4000-8000-000000000006");

    private readonly Contract _contract = new(receiver: "banking", sender: "ledger");

    [Fact]
    public async Task A_withdrawal_becomes_an_order_with_everything_that_the_bank_needs()
    {
        await _contract.NeedsAsync(
            "a withdrawal",
            "ledger.events.withdrawal-requested.v1",
            new
            {
                transactionId = Id(Withdrawal),
                amount = Amount(60.50m),
                currency = Currency("TRY"),
                from = new { ownerName = Text("Ayşe Yılmaz") },
                iban = Text(Iban),
            },
            api.ReceiveAsync);

        var received = await WaitForOrderAsync(Iban);
        received.Authorization.ShouldBe($"Bearer {FakeBank.ApiKey}");
        received.Order.GetRawText().ShouldBe(
            $$"""{"reference":"{{Withdrawal}}","amount":60.50,"currency":"TRY","iban":"{{Iban}}","name":"Ay\u015Fe Y\u0131lmaz"}""");
    }

    [Fact]
    public async Task The_ledger_hears_when_the_bank_has_paid()
    {
        var iban = BankingApi.NewIban();
        var id = await api.HearAboutWithdrawalAsync(iban);
        await WaitForOrderAsync(iban);

        var answer = await api.ReportAsync("transfer.executed", new { reference = id });

        answer.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await api.HearThatItIsPaidOutAsync(id);
    }

    [Fact]
    public async Task The_ledger_hears_when_and_why_the_bank_could_not_pay()
    {
        var iban = BankingApi.NewIban();
        var id = await api.HearAboutWithdrawalAsync(iban);
        await WaitForOrderAsync(iban);

        await api.ReportAsync("transfer.rejected", new { reference = id, reason = "AC04" });

        (await api.HearThatItIsReturnedAsync(id)).Reason.ShouldBe("AccountClosed");
    }

    [Fact]
    public async Task A_bank_that_does_not_say_why_is_believed_too()
    {
        var iban = BankingApi.NewIban();
        var id = await api.HearAboutWithdrawalAsync(iban);
        await WaitForOrderAsync(iban);

        await api.ReportAsync("transfer.rejected", new { reference = id });

        (await api.HearThatItIsReturnedAsync(id)).Reason.ShouldBe("Other");
    }

    [Fact]
    public async Task What_the_bank_refuses_at_once_is_not_asked_again()
    {
        var iban = BankingApi.NewIban();
        bank.WillAnswer(iban, FakeBank.Say("rejected", "BE01", HttpStatusCode.UnprocessableEntity));

        var id = await api.HearAboutWithdrawalAsync(iban);

        (await api.HearThatItIsReturnedAsync(id)).Reason.ShouldBe("NotTheOwner");
        bank.OrdersFor(iban).Count.ShouldBe(1);
    }

    /// <summary>
    /// The bank may have got the order, so to give the money back would be as wrong as to forget about it. All that helps
    /// is to ask again, under the same reference.
    /// </summary>
    [Theory]
    [InlineData("hangs up")]
    [InlineData("is broken")]
    [InlineData("does not know us")]
    [InlineData("talks nonsense")]
    [InlineData("says something new")]
    [InlineData("says nothing")]
    public async Task If_nobody_knows_whether_the_bank_has_the_order_it_is_asked_again(string trouble)
    {
        var iban = BankingApi.NewIban();
        bank.WillAnswer(
            iban,
            trouble switch
            {
                "hangs up" => FakeBank.HangUp,
                "is broken" => FakeBank.Write(HttpStatusCode.InternalServerError, "{}"),
                "does not know us" => FakeBank.Write(HttpStatusCode.Unauthorized, "{}"),
                "talks nonsense" => FakeBank.Write(HttpStatusCode.OK, "<html>Welcome!</html>"),
                "says something new" => FakeBank.Say("levitating"),
                _ => FakeBank.Write(HttpStatusCode.OK, "null"),
            },
            FakeBank.Say("executed"));

        var id = await api.HearAboutWithdrawalAsync(iban);

        await api.HearThatItIsPaidOutAsync(id);
        bank.OrdersFor(iban).Select(order => order.Reference).ShouldBe([id, id]);
    }

    /// <summary>The bank repeats a report until it hears that it has arrived. And it can report what it was just asked.</summary>
    [Fact]
    public async Task However_often_the_bank_says_it_the_ledger_hears_it_once()
    {
        var iban = BankingApi.NewIban();
        bank.WillAnswer(iban, FakeBank.Say("executed"));
        var id = await api.HearAboutWithdrawalAsync(iban);
        await api.HearThatItIsPaidOutAsync(id);

        var report = Guid.CreateVersion7();
        await api.ReportAsync("transfer.executed", new { reference = id }, report);
        await api.ReportAsync("transfer.executed", new { reference = id }, report);
        await api.ReportAsync("transfer.executed", new { reference = id });

        await WaitUntilAllIsDoneAsync();
        (await api.Broker.TakeAllAsync("ledger")).ShouldBeEmpty();
    }

    /// <summary>There are several workers, so one of them can wait while the others go on.</summary>
    [Fact]
    public async Task A_bank_that_takes_its_time_for_one_order_does_not_hold_up_the_others()
    {
        var (slow, fast) = (BankingApi.NewIban(), BankingApi.NewIban());
        bank.WillAnswer(slow, FakeBank.After(TimeSpan.FromSeconds(8), FakeBank.Say("executed")));
        bank.WillAnswer(fast, FakeBank.Say("executed"));
        await api.HearAboutWithdrawalAsync(slow);
        await WaitForOrderAsync(slow);
        var started = DateTime.UtcNow;

        var id = await api.HearAboutWithdrawalAsync(fast);

        await api.HearThatItIsPaidOutAsync(id);
        (DateTime.UtcNow - started).ShouldBeLessThan(TimeSpan.FromSeconds(6));
    }

    /// <summary>The bank is asked later, by a worker. Whoever wonders where the money is still finds that in the same trace.</summary>
    [Fact]
    public async Task The_trace_of_the_withdrawal_goes_on_at_the_bank()
    {
        const string Trace = "0af7651916cd43dd8448eb211c80319c";
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == Telemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        };
        ActivitySource.AddActivityListener(listener);
        var iban = BankingApi.NewIban();

        await api.HearAboutWithdrawalAsync(iban, traceParent: $"00-{Trace}-b7ad6b7169203331-01");

        (await WaitForOrderAsync(iban)).TraceParent.ShouldStartWith($"00-{Trace}-");
    }

    [Fact]
    public async Task The_ledger_gets_everything_that_it_needs_to_book_it()
    {
        var (good, bad) = (BankingApi.NewIban(), BankingApi.NewIban());
        bank.WillAnswer(good, FakeBank.Say("executed"));
        bank.WillAnswer(bad, FakeBank.Say("rejected", "AC04"));

        var paidOut = await api.HearAboutWithdrawalAsync(good);
        var returned = await api.HearAboutWithdrawalAsync(bad);

        ShouldBeKeptBy("banking", new Dictionary<string, ReceivedMessage>
        {
            ["a withdrawal that was paid out"] = await api.Ledger.HearAsWrittenAsync<CompleteWithdrawal>(
                command => command.TransactionId == paidOut),
            ["a withdrawal that could not be paid out"] = await api.Ledger.HearAsWrittenAsync<ReturnWithdrawal>(
                command => command.TransactionId == returned),
        });
    }

    private async Task<FakeBank.Received> WaitForOrderAsync(string iban) =>
        (await Eventually.GetAsync(() => Task.FromResult(bank.OrdersFor(iban)), orders => orders.Count > 0))[0];

    /// <summary>When the ledger hears of another withdrawal, all earlier reports have been dealt with.</summary>
    private async Task WaitUntilAllIsDoneAsync()
    {
        var iban = BankingApi.NewIban();
        var witness = await api.HearAboutWithdrawalAsync(iban);
        await WaitForOrderAsync(iban);
        await api.ReportAsync("transfer.executed", new { reference = witness });
        await api.HearThatItIsPaidOutAsync(witness);
    }
}
