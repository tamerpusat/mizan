namespace Mizan.Risk.Domain.Cases;

internal enum CaseStatus
{
    /// <summary>Nobody has decided yet.</summary>
    Open,

    /// <summary>The suspicion was right. The wallet stays frozen.</summary>
    Confirmed,

    /// <summary>Everything is fine. The wallet can be used.</summary>
    Dismissed,
}
