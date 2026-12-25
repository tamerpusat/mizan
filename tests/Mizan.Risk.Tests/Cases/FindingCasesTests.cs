using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Risk.Application.Messages;
using static Mizan.Risk.Tests.RiskApi;

namespace Mizan.Risk.Tests.Cases;

/// <summary>What the service makes of the payments that it hears about.</summary>
public sealed class FindingCasesTests(RiskApi api) : IClassFixture<RiskApi>
{
    private static readonly DateTimeOffset Morning = DateTimeOffset.UtcNow.AddHours(-3);

    /// <summary>Messages can overtake each other, so it must not matter which of the two comes first.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Whoever_passes_a_lot_of_money_on_at_once_is_stopped(bool isLastMessageFirst)
    {
        var (ayse, can, elif) = (NewWallet(), NewWallet("Can Demir"), NewWallet());
        Func<Task>[] messages =
        [
            () => api.HearAboutTransferAsync(ayse, can, 15_000, Morning),
            () => api.HearAboutTransferAsync(can, elif, 14_900, Morning.AddMinutes(10)),
        ];

        foreach (var message in isLastMessageFirst ? messages.Reverse() : messages)
        {
            await message();
        }

        var suspicion = await api.WaitForCaseAsync(can);
        (suspicion.Pattern, suspicion.IsUrgent, suspicion.Received, suspicion.Sent, suspicion.OwnerName)
            .ShouldBe(("PassThrough", true, 15_000m, 14_900m, "Can Demir"));
        (await api.Ledger.HearAsync<FreezeWallet>(command => command.WalletId == can.WalletId))
            .CaseId.ShouldBe(suspicion.Id);
        (await api.GetCasesAsync(ayse)).ShouldBeEmpty();
        (await api.GetCasesAsync(elif)).ShouldBeEmpty();
    }

    /// <summary>For whoever wants to hide where money goes, a bank is as good as another wallet.</summary>
    [Fact]
    public async Task Whoever_has_a_lot_of_money_paid_out_at_once_is_stopped_too()
    {
        var can = NewWallet();
        await api.HearAboutTransferAsync(NewWallet(), can, 15_000, Morning);

        await api.HearAboutWithdrawalAsync(can, 9_900, Morning.AddMinutes(10));
        await api.HearAboutWithdrawalAsync(can, 5_000, Morning.AddMinutes(11));

        var suspicion = await api.WaitForCaseAsync(can);
        (suspicion.Pattern, suspicion.IsUrgent, suspicion.Received, suspicion.Sent)
            .ShouldBe(("PassThrough", true, 15_000m, 14_900m));
        await api.Ledger.HearAsync<FreezeWallet>(command => command.WalletId == can.WalletId);
    }

    /// <summary>One payment after the other, each a little below what is looked at more closely, and it does not matter how.</summary>
    [Fact]
    public async Task Whoever_splits_a_large_amount_between_a_bank_and_other_customers_has_to_be_looked_at()
    {
        var can = NewWallet();

        await api.HearAboutWithdrawalAsync(can, 9_500, Morning);
        await api.HearAboutTransferAsync(can, NewWallet(), 9_500, Morning.AddHours(1));
        await api.HearAboutWithdrawalAsync(can, 9_500, Morning.AddHours(2));

        var suspicion = await api.WaitForCaseAsync(can);
        (suspicion.Pattern, suspicion.Sent, suspicion.Count).ShouldBe(("Splitting", 28_500m, 3));
    }

    [Fact]
    public async Task Whoever_takes_their_time_is_not_suspicious()
    {
        var (ayse, can, elif) = (NewWallet(), NewWallet(), NewWallet());

        await api.HearAboutTransferAsync(ayse, can, 15_000, Morning);
        await api.HearAboutTransferAsync(can, elif, 14_900, Morning.AddMinutes(61));

        await api.ShouldNotBeSuspiciousAsync(can);
    }

    [Fact]
    public async Task Whoever_is_paid_a_lot_by_many_people_has_to_be_looked_at()
    {
        var can = NewWallet();

        for (var minute = 0; minute < 10; minute++)
        {
            await api.HearAboutTransferAsync(NewWallet(), can, 1_000, Morning.AddMinutes(minute));
        }

        var suspicion = await api.WaitForCaseAsync(can);
        (suspicion.Pattern, suspicion.IsUrgent, suspicion.Received, suspicion.Count)
            .ShouldBe(("ManySenders", false, 10_000m, 10));

        await api.HearAboutTransferAsync(NewWallet(), can, 500, Morning.AddMinutes(10));
        var later = await api.WaitForCaseAsync(can, latest => latest.Count == 11);
        (later.Id, later.Received).ShouldBe((suspicion.Id, 10_500m));
    }

    [Fact]
    public async Task Whoever_is_paid_a_lot_by_the_same_person_is_not_suspicious()
    {
        var (ayse, can) = (NewWallet(), NewWallet());

        for (var minute = 0; minute < 10; minute++)
        {
            await api.HearAboutTransferAsync(ayse, can, 1_000, Morning.AddMinutes(minute));
        }

        await api.ShouldNotBeSuspiciousAsync(can);
    }

    [Fact]
    public async Task Whoever_splits_a_large_amount_has_to_be_looked_at()
    {
        var ayse = NewWallet();

        await api.HearAboutTransferAsync(ayse, NewWallet(), 9_000, Morning);
        await api.HearAboutTransferAsync(ayse, NewWallet(), 9_999.99m, Morning.AddHours(1));
        await api.HearAboutTransferAsync(ayse, NewWallet(), 10_000, Morning.AddMinutes(90));
        await api.HearAboutTransferAsync(ayse, NewWallet(), 8_999.99m, Morning.AddMinutes(91));
        await api.ShouldNotBeSuspiciousAsync(ayse);

        await api.HearAboutTransferAsync(ayse, NewWallet(), 9_500, Morning.AddHours(2));

        var suspicion = await api.WaitForCaseAsync(ayse);
        (suspicion.Pattern, suspicion.IsUrgent, suspicion.Sent, suspicion.Count)
            .ShouldBe(("Splitting", false, 28_499.99m, 3));
    }

    [Theory]
    [InlineData(-24, -1, 0)]
    [InlineData(-1, 0, -24)]
    public async Task What_is_older_than_a_day_does_not_count(params int[] hours)
    {
        var ayse = NewWallet();

        foreach (var hour in hours)
        {
            await api.HearAboutTransferAsync(ayse, NewWallet(), 9_500, Morning.AddHours(hour));
        }

        await api.ShouldNotBeSuspiciousAsync(ayse);
    }

    [Fact]
    public async Task What_no_rule_can_ask_for_any_more_is_forgotten()
    {
        var ayse = NewWallet();

        await api.HearAboutTransferAsync(ayse, NewWallet(), 1, Morning.AddHours(-25));
        await api.HearAboutTransferAsync(ayse, NewWallet(), 2, Morning);
        await api.ShouldNotBeSuspiciousAsync(ayse);

        await using var scope = api.Services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<DbSession>().QueryAsync<decimal>(
            "SELECT amount FROM movements WHERE wallet_id = @WalletId",
            new { ayse.WalletId },
            TestContext.Current.CancellationToken)).ShouldBe([-2]);
    }

    [Fact]
    public async Task A_wallet_has_one_case_and_it_can_become_urgent()
    {
        var can = NewWallet();
        for (var minute = 0; minute < 10; minute++)
        {
            await api.HearAboutTransferAsync(NewWallet(), can, 1_000, Morning.AddMinutes(minute));
        }

        var opened = await api.WaitForCaseAsync(can);
        await api.HearAboutTransferAsync(can, NewWallet(), 9_990, Morning.AddMinutes(20));

        var urgent = await api.WaitForCaseAsync(can, suspicion => suspicion.IsUrgent);
        (urgent.Id, urgent.Pattern, urgent.Received, urgent.Sent, urgent.Count)
            .ShouldBe((opened.Id, "PassThrough", 10_000m, 9_990m, null));
        (await api.Ledger.HearAsync<FreezeWallet>(command => command.WalletId == can.WalletId))
            .CaseId.ShouldBe(opened.Id);
    }
}
