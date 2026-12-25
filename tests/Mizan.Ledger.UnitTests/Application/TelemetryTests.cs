using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Mizan.Ledger.Application.Payments;
using Mizan.Ledger.Application.Payments.WithdrawMoney;
using Mizan.Ledger.Domain.Wallets;
using Mizan.Ledger.UnitTests.Domain;
using Mizan.UseCases.Diagnostics;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Mizan.Ledger.UnitTests.Application;

/// <summary>What a dashboard gets to see. The names are used outside of this code, in the folder ops.</summary>
public sealed class TelemetryTests : IDisposable
{
    private readonly ApplicationFixture _app = new();
    private readonly MetricCollector<double> _durations;

    public TelemetryTests() =>
        _durations = new MetricCollector<double>(_app.Meters, Telemetry.Name, "mizan.use_case.duration");

    [Fact]
    public async Task Success_is_measured_in_seconds()
    {
        var wallet = _app.GivenMyWallet();
        _app.Wallets.When(wallets => wallets.UpdateAsync(wallet, Arg.Any<CancellationToken>()))
            .Do(_ => _app.Clock.Advance(TimeSpan.FromMilliseconds(250)));

        await WithdrawAsync(wallet, 100);

        var measured = _durations.GetMeasurementSnapshot().ShouldHaveSingleItem();
        measured.Value.ShouldBe(0.25);
        measured.Tags.ShouldBe(
            new Dictionary<string, object?>
            {
                ["mizan.use_case"] = "WithdrawMoneyCommand",
                ["mizan.outcome"] = "succeeded",
            },
            ignoreOrder: true);
    }

    [Fact]
    public async Task Refusal_is_an_answer_and_comes_with_its_reason()
    {
        var wallet = _app.GivenMyWallet(status: WalletStatus.Frozen);

        await WithdrawAsync(wallet, 100);
        await WithdrawAsync(wallet, -5);

        Outcomes().ShouldBe([("refused", WalletErrors.Frozen.Code), ("refused", "Validation.Failed")]);
    }

    [Fact]
    public async Task Accident_is_a_failure()
    {
        var wallet = _app.GivenMyWallet();
        _app.Wallets.UpdateAsync(wallet, Arg.Any<CancellationToken>()).ThrowsAsync(new TimeoutException());

        await Should.ThrowAsync<TimeoutException>(() => WithdrawAsync(wallet, 100));

        Outcomes().ShouldBe([("failed", "System.TimeoutException")]);
    }

    /// <summary>Otherwise everybody who closes the browser at the wrong moment would set off an alert.</summary>
    [Fact]
    public async Task Client_that_hangs_up_is_not_a_failure()
    {
        var wallet = _app.GivenMyWallet();
        using var connection = new CancellationTokenSource();
        _app.Wallets.UpdateAsync(wallet, Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            await connection.CancelAsync();
            connection.Token.ThrowIfCancellationRequested();
        });

        await Should.ThrowAsync<OperationCanceledException>(() => WithdrawAsync(wallet, 100, connection.Token));

        Outcomes().ShouldBe([("cancelled", "System.OperationCanceledException")]);
    }

    public void Dispose()
    {
        _durations.Dispose();
        _app.Dispose();
    }

    private Task<Result<TransactionReceipt>> WithdrawAsync(
        Wallet wallet, decimal amount, CancellationToken? cancellation = null) =>
        _app.Sender.Send(
            new WithdrawMoneyCommand(wallet.Id, amount, TestData.BankAccount.Value, "key"), cancellation ?? TestContext.Current.CancellationToken);

    private IEnumerable<(object? Outcome, object? Error)> Outcomes() => _durations.GetMeasurementSnapshot()
        .Select(measured => (measured.Tags["mizan.outcome"], measured.Tags["error.type"]));
}
