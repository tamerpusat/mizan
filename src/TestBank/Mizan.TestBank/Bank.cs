using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Mizan.TestBank;

/// <summary>A bank for development and tests. It keeps its books in memory, and there is no money in it.</summary>
public sealed class Bank(PendingReports reports, IOptions<BankOptions> options, TimeProvider clock)
{
    private readonly ConcurrentDictionary<Guid, Transfer> _transfers = new();
    private readonly ConcurrentDictionary<Guid, Payment> _payments = new();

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

    public Payment? FindPayment(Guid reference) => _payments.GetValueOrDefault(reference);

    /// <summary>
    /// The customer has decided, or the bank has. That only counts the first time: people click twice, and use the button
    /// that leads back.
    /// </summary>
    public void Settle(Payment payment, Habit habit)
    {
        if (_payments.TryAdd(payment.Reference, payment))
        {
            Report($"payment.{payment.Status}", payment, habit);
        }
    }

    private async Task CarryOutAsync(TransferOrder order)
    {
        await Task.Delay(options.Value.TimeToPay, clock);

        var habit = Habits.Of(order.Iban);
        var outcome = habit == Habit.Closed
            ? new Transfer(order.Reference, "rejected", "AC04")
            : new Transfer(order.Reference, "executed");
        _transfers[order.Reference] = outcome;

        Report($"transfer.{outcome.Status}", outcome, habit);
    }

    private void Report(string type, object data, Habit habit)
    {
        if (habit == Habit.LosesReport)
        {
            return;
        }

        var report = new Report(Guid.CreateVersion7(), type, clock.GetUtcNow(), data);
        reports.Add(report);
        if (habit == Habit.ReportsTwice)
        {
            reports.Add(report);
        }
    }
}
