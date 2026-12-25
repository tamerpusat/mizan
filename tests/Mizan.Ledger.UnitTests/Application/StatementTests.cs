using Mizan.Ledger.Application.Wallets.GetStatement;
using Mizan.Ledger.Domain.Wallets;
using Mizan.Ledger.UnitTests.Domain;
using NSubstitute;

namespace Mizan.Ledger.UnitTests.Application;

public sealed class StatementTests : IDisposable
{
    private readonly ApplicationFixture _app = new();
    private readonly Guid _walletId = Guid.NewGuid();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(3, 3, null)]
    [InlineData(4, 3, 2L)]
    [InlineData(0, 0, null)]
    public async Task Cursor_is_only_given_when_there_is_more_to_read(int stored, int returned, long? cursor)
    {
        const int pageSize = 3;
        _app.WalletQueries.IsOwnedByAsync(_walletId, _app.UserId, Arg.Any<CancellationToken>()).Returns(true);
        _app.WalletQueries.GetStatementAsync(_walletId, null, pageSize + 1, Arg.Any<CancellationToken>())
            .Returns([.. Enumerable.Range(0, stored).Select(i => Line(stored - i))]);

        var page = (await _app.Sender.Send(new GetStatementQuery(_walletId, null, pageSize), Cancellation)).Value;

        page.Lines.Count.ShouldBe(returned);
        page.NextCursor.ShouldBe(cursor);
    }

    [Fact]
    public async Task Someone_elses_wallet_looks_like_it_does_not_exist()
    {
        var result = await _app.Sender.Send(new GetStatementQuery(_walletId, null, 10), Cancellation);

        result.Error.ShouldBe(WalletErrors.NotFound);
    }

    public void Dispose() => _app.Dispose();

    private static StatementLine Line(int entryId) =>
        new(entryId, Guid.NewGuid(), "Deposit", 1, 1, null, null, null, TestData.Now);
}
