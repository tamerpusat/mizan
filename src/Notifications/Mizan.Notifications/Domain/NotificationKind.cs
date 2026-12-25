namespace Mizan.Notifications.Domain;

internal enum NotificationKind
{
    MoneyAdded,
    MoneyNotPaidOut,
    MoneyPaidOut,
    MoneyReceived,
    MoneyReturned,
    MoneyTakenBack,
    WalletFrozen,
    WalletUnfrozen,
}
