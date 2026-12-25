namespace Mizan.Banking.Domain.Payouts;

/// <summary>Why a bank does not pay, as far as it helps a customer to know it.</summary>
internal enum RejectionReason
{
    AccountUnknown,
    AccountClosed,
    AccountBlocked,

    /// <summary>The account is in somebody else's name.</summary>
    NotTheOwner,

    /// <summary>Something that only the bank can explain.</summary>
    Other,
}

/// <summary>The words that banks have agreed on for this: the external status reasons of ISO 20022.</summary>
internal static class ReasonCode
{
    public static RejectionReason Meaning(string? code) => code switch
    {
        "AC01" => RejectionReason.AccountUnknown,
        "AC04" => RejectionReason.AccountClosed,
        "AC06" => RejectionReason.AccountBlocked,
        "BE01" => RejectionReason.NotTheOwner,
        _ => RejectionReason.Other,
    };
}
