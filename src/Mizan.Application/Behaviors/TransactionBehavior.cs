using MediatR;
using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Persistence;
using Mizan.SharedKernel;

namespace Mizan.Application.Behaviors;

/// <summary>
/// Gives every command one transaction: committed if the handler succeeds, rolled back if it returns a
/// failure or throws. Handlers never deal with transactions themselves.
/// </summary>
internal sealed class TransactionBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ITransactionalRequest
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginAsync(cancellationToken);

        var response = await next(cancellationToken);

        if (response.IsSuccess)
        {
            // Not cancellable: a client that hangs up at this moment must not leave the outcome unknown.
            await transaction.CommitAsync(CancellationToken.None);
        }

        return response;
    }
}
