namespace Mizan.Risk.Domain.Rules;

/// <summary>What makes a wallet suspicious.</summary>
internal enum Pattern
{
    /// <summary>
    /// A lot of money arrives and is passed on at once. Whoever does that is often paid for hiding where stolen money
    /// goes.
    /// </summary>
    PassThrough,

    /// <summary>Many people pay a lot of money together, as they do when somebody runs an illegal game.</summary>
    ManySenders,

    /// <summary>Several payments that are all a little below what is looked at more closely.</summary>
    Splitting,
}
