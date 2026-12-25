using Mizan.Ledger.Application.Payments.WithdrawMoney;
using Mizan.Ledger.Application.Wallets.GetMyWallets;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.Ledger.UnitTests.Domain;
using Mizan.UseCases;
using Mizan.UseCases.Behaviors;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Mizan.Ledger.UnitTests.Application;

public sealed class PipelineTests : IDisposable
{
    private readonly ApplicationFixture _app = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Malformed_input_is_refused_before_a_transaction_is_opened()
    {
        var result = await _app.Sender.Send(Withdraw(Guid.NewGuid(), -5, ""), Cancellation);

        var error = result.Error.ShouldBeOfType<ValidationError>();
        error.Fields.Select(field => field.Field).ShouldBe(["amount", "idempotencyKey"], ignoreOrder: true);
        _app.UnitOfWork.DidNotReceive().Begin();
    }

    [Fact]
    public async Task Successful_command_does_all_its_work_inside_one_transaction()
    {
        var wallet = _app.GivenMyWallet();

        var result = await _app.Sender.Send(Withdraw(wallet.Id, 100, "key"), Cancellation);

        result.IsSuccess.ShouldBeTrue();
        Received.InOrder(() =>
        {
            _app.UnitOfWork.Begin();
            _app.IdempotencyStore.TryReserveAsync(
                _app.UserId, "key", Arg.Any<string>(), Arg.Any<CancellationToken>());
            _app.Ledger.AddAsync(Arg.Any<LedgerTransaction>(), Arg.Any<CancellationToken>());
            _app.Wallets.UpdateAsync(wallet, Arg.Any<CancellationToken>());
            _app.IdempotencyStore.SaveResponseAsync(
                _app.UserId, "key", Arg.Any<string>(), Arg.Any<CancellationToken>());
            _app.Transaction.CommitAsync(CancellationToken.None);
        });
    }

    [Fact]
    public async Task Refused_command_is_rolled_back_together_with_its_idempotency_key()
    {
        var wallet = _app.GivenMyWallet(status: WalletStatus.Frozen);

        var result = await _app.Sender.Send(Withdraw(wallet.Id, 100, "key"), Cancellation);

        result.Error.ShouldBe(WalletErrors.Frozen);
        await _app.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await _app.Transaction.Received(1).DisposeAsync();
        await _app.IdempotencyStore.DidNotReceive().SaveResponseAsync(
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Exception_in_the_handler_rolls_back_and_is_not_swallowed()
    {
        var wallet = _app.GivenMyWallet();
        _app.Wallets.UpdateAsync(wallet, Arg.Any<CancellationToken>()).ThrowsAsync(new TimeoutException());

        await Should.ThrowAsync<TimeoutException>(
            () => _app.Sender.Send(Withdraw(wallet.Id, 100, "key"), Cancellation));

        await _app.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await _app.Transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Queries_run_without_a_transaction()
    {
        await _app.Sender.Send(new GetMyWalletsQuery(), Cancellation);

        _app.UnitOfWork.DidNotReceive().Begin();
    }

    [Fact]
    public async Task Repeated_request_gets_the_first_response_and_does_nothing()
    {
        var wallet = _app.GivenMyWallet();
        var command = Withdraw(wallet.Id, 100.50m, "key");
        var stored = CaptureStoredResponse();
        var first = await _app.Sender.Send(command, Cancellation);

        _app.Ledger.ClearReceivedCalls();
        GivenKeyIsTaken(stored());
        var second = await _app.Sender.Send(command, Cancellation);

        second.Value.ShouldBe(first.Value);
        await _app.Ledger.DidNotReceive().AddAsync(Arg.Any<LedgerTransaction>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Same_key_for_a_different_amount_is_refused()
    {
        var wallet = _app.GivenMyWallet();
        var stored = CaptureStoredResponse();
        await _app.Sender.Send(Withdraw(wallet.Id, 100, "key"), Cancellation);

        GivenKeyIsTaken(stored());
        var result = await _app.Sender.Send(Withdraw(wallet.Id, 999, "key"), Cancellation);

        result.Error.ShouldBe(IdempotencyErrors.KeyReused);
    }

    public void Dispose() => _app.Dispose();

    private static WithdrawMoneyCommand Withdraw(Guid walletId, decimal amount, string idempotencyKey) =>
        new(walletId, amount, TestData.BankAccount.Value, idempotencyKey);

    /// <summary>Remembers what the pipeline stores, the way the database would.</summary>
    private Func<StoredResponse> CaptureStoredResponse()
    {
        var fingerprint = string.Empty;
        var response = string.Empty;
        _app.IdempotencyStore
            .TryReserveAsync(
                Arg.Any<Guid>(), Arg.Any<string>(), Arg.Do<string>(value => fingerprint = value), Arg.Any<CancellationToken>())
            .Returns(true);
        _app.IdempotencyStore
            .SaveResponseAsync(
                Arg.Any<Guid>(), Arg.Any<string>(), Arg.Do<string>(value => response = value), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // A copy is taken here, because the next request overwrites the captured values.
        return () => new StoredResponse(fingerprint, response);
    }

    private void GivenKeyIsTaken(StoredResponse stored)
    {
        _app.IdempotencyStore
            .TryReserveAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _app.IdempotencyStore
            .GetAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(stored);
    }
}
