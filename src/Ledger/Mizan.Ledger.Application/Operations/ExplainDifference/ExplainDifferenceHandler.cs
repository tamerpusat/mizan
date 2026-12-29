using Mizan.Ledger.Domain.Bank;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.ExplainDifference;

internal sealed class ExplainDifferenceHandler(IBankBooks bank, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<ExplainDifferenceCommand>
{
    public async Task<Result> Handle(ExplainDifferenceCommand command, CancellationToken cancellationToken)
    {
        var difference = await bank.FindDifferenceAsync(command.Reference, cancellationToken);
        if (difference is null)
        {
            return BankErrors.NoDifference;
        }

        await bank.AddAsync(
            new Explanation(difference, command.Note.Trim(), currentUser.Id, clock.GetUtcNow()), cancellationToken);
        return Result.Success();
    }
}
