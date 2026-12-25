using Microsoft.Extensions.DependencyInjection;
using Mizan.Ledger.Application.Messages;
using Mizan.UseCases;
using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.IntegrationTests.Infrastructure;

/// <summary>Puts money into wallets for tests that are about something else, without the detour through the bank.</summary>
internal static class Deposits
{
    /// <returns>The id of the deposit.</returns>
    public static async Task<Guid> DepositAsync(this IServiceProvider services, Guid walletId, decimal amount)
    {
        var id = Guid.CreateVersion7();
        await using var scope = services.CreateAsyncScope();
        await using var transaction = scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Begin();
        await scope.ServiceProvider.GetRequiredService<IMessageHandler<DepositMoneyMessage>>().HandleAsync(
            new DepositMoneyMessage(id, walletId, amount, "TRY"),
            new MessageContext(id, DateTimeOffset.UtcNow),
            TestContext.Current.CancellationToken);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        return id;
    }
}
