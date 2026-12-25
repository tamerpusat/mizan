using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Mizan.TestBank;

/// <summary>A bank for development and tests. It keeps its books in memory, and there is no money in it.</summary>
public sealed class Bank(PendingReports reports, IOptions<BankOptions> options, TimeProvider clock)
{
    private readonly ConcurrentDictionary<Guid, Transfer> _transfers = new();

    /// <returns>The transfer as it is now, and whether the bank has heard of it for the first time.</returns>
    public (Transfer Transfer, bool IsNew) Order(TransferOrder order)
    {
        var pending = new Transfer(order.Reference, "pending");
        var transfer = _transfers.GetOrAdd(order.Reference, pending);
        if (!ReferenceEquals(transfer, pending))
        {
            return (transfer, IsNew: false);
        }

        _ = CarryOutAsync(order);
        return (transfer, IsNew: true);
    }

    private async Task CarryOutAsync(TransferOrder order)
    {
        await Task.Delay(options.Value.TimeToPay, clock);

        var habit = Habits.Of(order.Iban);
        var outcome = habit == Habit.Closed
            ? new Transfer(order.Reference, "rejected", "AC04")
            : new Transfer(order.Reference, "executed");
        _transfers[order.Reference] = outcome;

        if (habit != Habit.LosesReport)
        {
            var report = new Report(Guid.CreateVersion7(), $"transfer.{outcome.Status}", clock.GetUtcNow(), outcome);
            reports.Add(report);
            if (habit == Habit.ReportsTwice)
            {
                reports.Add(report);
            }
        }
    }
}
