namespace Mizan.Banking.Domain.TopUps;

/// <summary>What the bank says about the payment of a customer.</summary>
internal enum PaymentState
{
    /// <summary>The customer has not paid. They may still be about to.</summary>
    Open,

    /// <summary>The money is at the bank.</summary>
    Paid,

    /// <summary>The customer has changed their mind, or the bank has declined the payment.</summary>
    Failed,
}
