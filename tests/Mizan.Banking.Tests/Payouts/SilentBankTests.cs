namespace Mizan.Banking.Tests.Payouts;

/// <summary>Somebody has to notice that nothing comes any more, or the money would be on its way forever.</summary>
public sealed class SilentBankTests(ImpatientBankingApi api, FakeBank bank) : IClassFixture<ImpatientBankingApi>
{
    [Fact]
    public Task If_the_bank_reports_nothing_it_is_asked() => ShouldBeAskedUntilItHasPaidAsync(
        FakeBank.Say("pending", code: HttpStatusCode.Created), FakeBank.Say("pending"), FakeBank.Say("executed"));

    [Fact]
    public Task If_the_bank_does_not_answer_it_is_asked_again() => ShouldBeAskedUntilItHasPaidAsync(
        FakeBank.After(TimeSpan.FromMinutes(1), FakeBank.Say("executed")), FakeBank.Say("executed"));

    [Fact]
    public Task If_the_bank_falls_silent_in_the_middle_of_its_answer_it_is_asked_again() =>
        ShouldBeAskedUntilItHasPaidAsync(FakeBank.FallSilent, FakeBank.Say("executed"));

    private async Task ShouldBeAskedUntilItHasPaidAsync(params FakeBank.Answer[] answers)
    {
        var iban = BankingApi.NewIban();
        bank.WillAnswer(iban, answers);

        var id = await api.HearAboutWithdrawalAsync(iban);

        await api.HearThatItIsPaidOutAsync(id);
        bank.OrdersFor(iban).Select(order => order.Reference).ShouldBe(answers.Select(_ => id));
    }
}
