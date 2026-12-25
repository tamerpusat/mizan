using Mizan.Banking.Domain.TopUps;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Banking.Application.TopUps.GetTopUp;

internal sealed class GetTopUpHandler(ITopUpRepository topUps, ICurrentUser currentUser)
    : IQueryHandler<GetTopUpQuery, TopUpOverview>
{
    public async Task<Result<TopUpOverview>> Handle(GetTopUpQuery query, CancellationToken cancellationToken)
    {
        var topUp = await topUps.GetAsync(query.Id, cancellationToken);
        return topUp is null || topUp.OwnerId != currentUser.Id
            ? TopUpErrors.NotFound
            : new TopUpOverview(
                topUp.Id, topUp.WalletId, topUp.Amount.Amount, topUp.Amount.Currency.Code, topUp.Status.ToString());
    }
}
