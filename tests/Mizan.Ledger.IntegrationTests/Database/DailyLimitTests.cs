using Mizan.Ledger.Application.Operations.ReverseTransaction;
using Mizan.Ledger.IntegrationTests.Infrastructure;

namespace Mizan.Ledger.IntegrationTests.Database;

public sealed class DailyLimitTests(PostgresServer server)
{
    [Fact]
    public async Task The_limit_covers_a_moving_window_of_24_hours()
    {
        await using var app = await ApplicationHost.StartAsync(server);
        var sender = await app.NewWalletAsync(balance: 200_000);
        var recipient = await app.NewWalletAsync(balance: 0);
        (await app.TransferAsync(sender, recipient, 30_000)).IsSuccess.ShouldBeTrue();

        app.Clock.Advance(TimeSpan.FromHours(12));
        (await app.TransferAsync(sender, recipient, 20_000)).IsSuccess.ShouldBeTrue();
        (await app.TransferAsync(sender, recipient, 0.01m)).Error.Code.ShouldBe("Transfer.DailyLimitExceeded");

        // The first 30,000 drop out of the window, the later 20,000 are still in it.
        app.Clock.Advance(TimeSpan.FromHours(12) + TimeSpan.FromSeconds(1));
        (await app.TransferAsync(sender, recipient, 30_000.01m)).Error.Code.ShouldBe("Transfer.DailyLimitExceeded");
        (await app.TransferAsync(sender, recipient, 30_000)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Money_that_came_back_does_not_count_and_neither_does_money_received()
    {
        await using var app = await ApplicationHost.StartAsync(server);
        var sender = await app.NewWalletAsync(balance: 100_000);
        var recipient = await app.NewWalletAsync(balance: 100_000);
        (await app.TransferAsync(recipient, sender, 50_000)).IsSuccess.ShouldBeTrue();
        var mistake = await app.TransferAsync(sender, recipient, 50_000);
        (await app.TransferAsync(sender, recipient, 1)).Error.Code.ShouldBe("Transfer.DailyLimitExceeded");

        var reversal = await app.SendAsync(
            sender.OwnerId, new ReverseTransactionCommand(mistake.Value.TransactionId, "Wrong recipient"));

        reversal.IsSuccess.ShouldBeTrue();
        (await app.TransferAsync(sender, recipient, 50_000)).IsSuccess.ShouldBeTrue();
    }
}
