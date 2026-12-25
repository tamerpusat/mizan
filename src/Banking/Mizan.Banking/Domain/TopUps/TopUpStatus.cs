namespace Mizan.Banking.Domain.TopUps;

internal enum TopUpStatus
{
    /// <summary>The customer was sent to the bank.</summary>
    Started,

    /// <summary>The money has arrived at the bank.</summary>
    Paid,

    /// <summary>It has not, and nobody expects it any more.</summary>
    NotPaid,
}
