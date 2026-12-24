using MediatR;
using Mizan.SharedKernel;

namespace Mizan.Application.Abstractions.Messaging;

/// <summary>Marks requests that change state and therefore run inside a database transaction.</summary>
public interface ITransactionalRequest;

public interface ICommand : IRequest<Result>, ITransactionalRequest;

public interface ICommand<TResponse> : IRequest<Result<TResponse>>, ITransactionalRequest;

/// <summary>Reads data and changes nothing, so it runs without a transaction.</summary>
public interface IQuery<TResponse> : IRequest<Result<TResponse>>;

/// <summary>
/// A command that is safe to send twice. The second time, the caller gets the response of the first
/// run and nothing happens again.
/// </summary>
public interface IIdempotentCommand<TResponse> : ICommand<TResponse>, IIdempotentRequest;

public interface IIdempotentRequest
{
    /// <summary>Chosen by the client, once per intended action.</summary>
    string IdempotencyKey { get; }
}
