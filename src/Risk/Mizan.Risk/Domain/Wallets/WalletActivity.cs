namespace Mizan.Risk.Domain.Wallets;

/// <summary>
/// What a wallet has done lately, without what somebody has already looked at. Money comes from other customers, and
/// leaves to them or to a bank. What somebody adds to their own wallet is not in here, because it is not suspicious.
/// </summary>
/// <param name="WalletId">Whose activity it is.</param>
/// <param name="Currency">The currency of all amounts.</param>
/// <param name="ReceivedInAnHour">How much money has arrived.</param>
/// <param name="SentInAnHour">How much money has left.</param>
/// <param name="ReceivedInADay">How much money has arrived.</param>
/// <param name="SendersInADay">From how many different wallets.</param>
/// <param name="SentAlmostLargeInADay">How much money has left in payments that are a little below a large amount.</param>
/// <param name="AlmostLargePaymentsInADay">How many of these there were.</param>
internal sealed record WalletActivity(
    Guid WalletId,
    string Currency,
    decimal ReceivedInAnHour,
    decimal SentInAnHour,
    decimal ReceivedInADay,
    int SendersInADay,
    decimal SentAlmostLargeInADay,
    int AlmostLargePaymentsInADay);
