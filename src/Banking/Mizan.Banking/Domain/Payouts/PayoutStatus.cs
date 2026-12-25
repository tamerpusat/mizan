namespace Mizan.Banking.Domain.Payouts;

internal enum PayoutStatus
{
    /// <summary>Nobody knows yet whether the bank has got the order.</summary>
    Waiting,

    /// <summary>The bank has got the order, and has not said what has become of it.</summary>
    Accepted,

    /// <summary>The bank has paid.</summary>
    Completed,

    /// <summary>The bank could not or did not want to pay. The money is still here.</summary>
    Rejected,
}
