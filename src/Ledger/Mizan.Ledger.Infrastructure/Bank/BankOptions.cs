using System.ComponentModel.DataAnnotations;

namespace Mizan.Ledger.Infrastructure.Bank;

internal sealed class BankOptions
{
    public const string Section = "Bank";

    /// <summary>By how much the clock of the bank may differ from the one here.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "01:00:00")]
    public TimeSpan ClockTolerance { get; init; } = TimeSpan.FromSeconds(10);
}
