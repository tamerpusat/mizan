namespace Mizan.Ledger.Application.Payments;

internal static class DailyLimit
{
    /// <summary>Not a calendar day, or somebody could send twice as much around midnight.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(24);
}
