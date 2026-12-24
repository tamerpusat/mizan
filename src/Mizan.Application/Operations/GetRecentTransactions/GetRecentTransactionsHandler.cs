using Mizan.Application.Abstractions.Messaging;
using Mizan.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Application.Operations.GetRecentTransactions;

internal sealed class GetRecentTransactionsHandler(IOperationsQueries operations, IWalletRepository wallets)
    : IQueryHandler<GetRecentTransactionsQuery, IReadOnlyList<TransactionOverview>>
{
    public async Task<Result<IReadOnlyList<TransactionOverview>>> Handle(
        GetRecentTransactionsQuery query, CancellationToken cancellationToken)
    {
        if (query.WalletNumber is null)
        {
            return Result.Success(await operations.GetRecentTransactionsAsync(query.Limit, cancellationToken));
        }

        var number = WalletNumber.Parse(query.WalletNumber);
        if (number.IsFailure)
        {
            return number.Error;
        }

        var walletId = await wallets.FindIdAsync(number.Value, cancellationToken);
        if (walletId is null)
        {
            return WalletErrors.NotFound;
        }

        return Result.Success(
            await operations.GetTransactionsOfWalletAsync(walletId.Value, query.Limit, cancellationToken));
    }
}
