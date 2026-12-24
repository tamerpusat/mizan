using Mizan.Risk.Domain.Cases;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Risk.Application.DecideCase;

internal sealed class DecideCaseHandler(ICaseRepository cases, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<DecideCaseCommand>
{
    public async Task<Result> Handle(DecideCaseCommand command, CancellationToken cancellationToken)
    {
        var suspicion = await cases.GetForUpdateAsync(command.CaseId, cancellationToken);
        if (suspicion is null)
        {
            return CaseErrors.NotFound;
        }

        var now = clock.GetUtcNow();
        var decided = command.IsSuspicionRight
            ? suspicion.Confirm(currentUser.Id, now)
            : suspicion.Dismiss(currentUser.Id, now);
        if (decided.IsFailure)
        {
            return decided;
        }

        await cases.UpdateAsync(suspicion, cancellationToken);
        return Result.Success();
    }
}
