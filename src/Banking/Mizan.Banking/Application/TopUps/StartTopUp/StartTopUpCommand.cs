using Mizan.UseCases;

namespace Mizan.Banking.Application.TopUps.StartTopUp;

/// <summary>
/// Needs no key against being sent twice: no money moves before the customer pays at the bank, and they only do that once.
/// </summary>
/// <param name="WalletId">Where the money belongs.</param>
/// <param name="Amount">How much, in the currency of the wallet.</param>
internal sealed record StartTopUpCommand(Guid WalletId, decimal Amount) : ICommand<StartedTopUp>;

/// <param name="Id">Identifies the payment.</param>
/// <param name="PaymentPage">Where the customer has to go to pay.</param>
internal sealed record StartedTopUp(Guid Id, string PaymentPage);
