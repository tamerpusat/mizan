using Mizan.UseCases;

namespace Mizan.Banking.Application.TopUps.GetTopUp;

internal sealed record GetTopUpQuery(Guid Id) : IQuery<TopUpOverview>;

/// <param name="Id">Identifies the payment.</param>
/// <param name="WalletId">Where the money belongs.</param>
/// <param name="Amount">How much it is.</param>
/// <param name="Currency">The currency of the wallet.</param>
/// <param name="Status">"Started", "Paid" or "NotPaid".</param>
internal sealed record TopUpOverview(Guid Id, Guid WalletId, decimal Amount, string Currency, string Status);
