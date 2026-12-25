using System.Diagnostics;
using Mizan.Banking.Domain;
using Mizan.UseCases;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Banking.Application;

/// <summary>
/// Claims a matter, asks the bank, and remembers what it says. Nothing of that shares a transaction: the bank can take its
/// time, and nobody should have to wait for a lock or a connection because of that.
/// </summary>
/// <typeparam name="TMatter">What the bank is asked about.</typeparam>
/// <typeparam name="TAnswer">What it can say.</typeparam>
internal abstract class BankDesk<TMatter, TAnswer>(IUnitOfWork unitOfWork, TimeProvider clock) : IBankDesk
    where TMatter : class, IBankMatter
{
    /// <summary>
    /// Whoever takes longer has probably died, and somebody else takes over. That does no harm if it is not true: the bank
    /// can be asked the same thing as often as one likes.
    /// </summary>
    public static readonly TimeSpan TimeToAsk = TimeSpan.FromMinutes(1);

    protected DateTimeOffset Now => clock.GetUtcNow();

    public async Task<bool> ServeNextAsync(CancellationToken cancellationToken)
    {
        TMatter? matter = null;
        var now = Now;
        await InTransactionAsync(
            async () => matter = await ClaimNextAsync(now, now + TimeToAsk, cancellationToken), cancellationToken);
        if (matter is null)
        {
            return false;
        }

        using var span = Telemetry.ContinueTrace(matter.TraceParent, "ask bank", ActivityKind.Client);
        Func<Task> remember;
        try
        {
            var answer = await AskAsync(matter, cancellationToken);
            remember = () => RememberAsync(matter, answer, cancellationToken);
        }
        catch (BankUnavailableException exception)
        {
            span?.SetStatus(ActivityStatusCode.Error, exception.Message);
            remember = () => RememberSilenceAsync(matter, cancellationToken);
        }

        await InTransactionAsync(remember, cancellationToken);
        return true;
    }

    /// <summary>
    /// Finds the next matter, and keeps everybody else away from it until the given moment. So whoever gets it need not
    /// hold a lock while the bank is thinking.
    /// </summary>
    protected abstract Task<TMatter?> ClaimNextAsync(
        DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken);

    protected abstract Task<TAnswer> AskAsync(TMatter matter, CancellationToken cancellationToken);

    /// <summary>
    /// Has to look first what is known by now: while the bank was thinking, it may already have said something on its own.
    /// </summary>
    protected abstract Task RememberAsync(TMatter matter, TAnswer answer, CancellationToken cancellationToken);

    /// <summary>The bank has not given a usable answer.</summary>
    protected abstract Task RememberSilenceAsync(TMatter matter, CancellationToken cancellationToken);

    private async Task InTransactionAsync(Func<Task> action, CancellationToken cancellationToken)
    {
        await using var transaction = unitOfWork.Begin();
        await action();
        await transaction.CommitAsync(cancellationToken);
    }
}
