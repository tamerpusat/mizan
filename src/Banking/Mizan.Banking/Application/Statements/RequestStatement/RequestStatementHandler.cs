using Mizan.Banking.Domain.Statements;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Banking.Application.Statements.RequestStatement;

internal sealed class RequestStatementHandler(IBankDays days, TimeProvider clock) : ICommandHandler<RequestStatementCommand>
{
    public async Task<Result> Handle(RequestStatementCommand command, CancellationToken cancellationToken)
    {
        var day = await days.GetCurrentForUpdateAsync(cancellationToken);
        day.Request(clock.GetUtcNow());
        await days.UpdateAsync(day, cancellationToken);
        return Result.Success();
    }
}
