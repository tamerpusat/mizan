using Microsoft.Extensions.Options;

namespace Mizan.TestBank;

/// <summary>A bank for development and tests. There is no money in it, but it keeps its books like a real one.</summary>
public sealed class Bank(IJournal journal, PendingReports reports, IOptions<BankOptions> options, TimeProvider clock)
    : IDisposable
{
    private readonly Dictionary<Guid, Transfer> _transfers = [];
    private readonly Dictionary<Guid, TransferOrder> _unfinished = [];
    private readonly Dictionary<Guid, PaymentSettled> _payments = [];
    private readonly List<Movement> _movements = [];

    /// <summary>One after the other, so that nobody sees half of something.</summary>
    private readonly SemaphoreSlim _turn = new(1);

    public void Dispose() => _turn.Dispose();

    /// <summary>Remembers what has happened before, and goes on with what was not finished.</summary>
    public async Task OpenAsync()
    {
        foreach (var fact in await journal.ReadAsync())
        {
            Remember(fact);
        }

        foreach (var order in _unfinished.Values)
        {
            _ = CarryOutAsync(order);
        }
    }

    /// <returns>The transfer as it is now, and whether the bank has heard of it for the first time.</returns>
    public Task<(Transfer Transfer, bool IsNew)> OrderAsync(TransferOrder order) => InTurnAsync(async () =>
    {
        if (_transfers.TryGetValue(order.Reference, out var known))
        {
            return (known, IsNew: false);
        }

        await WriteAsync(new OrderAccepted(order));
        _ = CarryOutAsync(order);
        return (_transfers[order.Reference], IsNew: true);
    });

    public Task<Payment?> FindPaymentAsync(Guid reference) => InTurnAsync(() => Task.FromResult(
        _payments.TryGetValue(reference, out var settled) && !settled.IsSecret ? settled.Payment : null));

    /// <summary>
    /// The customer has decided, or the bank has. That only counts the first time: people click twice, and use the button
    /// that leads back.
    /// </summary>
    /// <param name="request">What had to be paid.</param>
    /// <param name="failure">Why it was not paid. Null if it was.</param>
    /// <param name="habit">What the bank makes of it.</param>
    public Task SettleAsync(PaymentRequest request, string? failure, Habit habit) => InTurnAsync(async () =>
    {
        if (_payments.ContainsKey(request.Reference))
        {
            return false;
        }

        var payment = new Payment(request.Reference, failure is null ? "succeeded" : "failed", failure);
        var settled = new PaymentSettled(payment, IsSecret: habit == Habit.KeepsSilent);
        await (failure is null && habit != Habit.OnlyPromises
            ? WriteAsync(settled, Move(request.Reference, request.Amount, request.Currency))
            : WriteAsync(settled));

        Report($"payment.{payment.Status}", payment, habit);
        return true;
    });

    /// <summary>What has moved on all accounts until now.</summary>
    public Task<IReadOnlyList<Movement>> GetMovementsAsync() =>
        InTurnAsync(() => Task.FromResult<IReadOnlyList<Movement>>([.. _movements]));

    private async Task CarryOutAsync(TransferOrder order)
    {
        await Task.Delay(options.Value.TimeToPay, clock);

        var habit = Habits.Of(order.Iban);
        await InTurnAsync(async () =>
        {
            var outcome = habit == Habit.Closed
                ? new Transfer(order.Reference, "rejected", "AC04")
                : new Transfer(order.Reference, "executed");
            var movements = Enumerable
                .Range(0, habit switch { Habit.Closed => 0, Habit.PaysTwice => 2, _ => 1 })
                .Select(_ => Move(order.Reference, -order.Amount, order.Currency));
            await WriteAsync([new OrderFinished(outcome), .. movements]);

            Report($"transfer.{outcome.Status}", outcome, habit);
            return outcome;
        });
    }

    private Movement Move(Guid reference, decimal amount, string currency)
    {
        var now = clock.GetUtcNow();
        return new Movement(Guid.CreateVersion7(now), reference, amount, currency, now);
    }

    private async Task WriteAsync(params Fact[] facts)
    {
        await journal.AppendAsync(facts);
        foreach (var fact in facts)
        {
            Remember(fact);
        }
    }

    private void Remember(Fact fact)
    {
        switch (fact)
        {
            case OrderAccepted accepted:
                _unfinished[accepted.Order.Reference] = accepted.Order;
                _transfers[accepted.Order.Reference] = new Transfer(accepted.Order.Reference, "pending");
                break;
            case OrderFinished finished:
                _unfinished.Remove(finished.Transfer.Reference);
                _transfers[finished.Transfer.Reference] = finished.Transfer;
                break;
            case PaymentSettled settled:
                _payments[settled.Payment.Reference] = settled;
                break;
            case Movement movement:
                _movements.Add(movement);
                break;
        }
    }

    private void Report(string type, object data, Habit habit)
    {
        if (habit is Habit.LosesReport or Habit.KeepsSilent)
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

    private async Task<T> InTurnAsync<T>(Func<Task<T>> action)
    {
        await _turn.WaitAsync();
        try
        {
            return await action();
        }
        finally
        {
            _turn.Release();
        }
    }
}
