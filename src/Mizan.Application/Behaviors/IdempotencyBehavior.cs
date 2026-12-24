using System.Security.Cryptography;
using System.Text.Json;
using MediatR;
using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Persistence;
using Mizan.Application.Abstractions.Security;
using Mizan.SharedKernel;

namespace Mizan.Application.Behaviors;

/// <summary>
/// Makes a command run at most once per idempotency key. The key is saved in the same transaction as
/// the command's own work, so there is no moment in which one exists without the other. A refused
/// command is rolled back together with its key, which leaves the key free for another attempt.
/// </summary>
internal sealed class IdempotencyBehavior<TRequest, TResponse>(IIdempotencyStore store, ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IIdempotentRequest
    where TResponse : Result, IFailureFactory<TResponse>
{
    private static readonly JsonSerializerOptions ResponseFormat = new(JsonSerializerDefaults.Web)
    {
        Converters = { new ResultJsonConverter() },
    };

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var key = request.IdempotencyKey;
        var fingerprint = Fingerprint(request);

        if (!await store.TryReserveAsync(userId, key, fingerprint, cancellationToken))
        {
            var stored = await store.GetAsync(userId, key, cancellationToken);
            return stored.Fingerprint == fingerprint
                ? JsonSerializer.Deserialize<TResponse>(stored.Response, ResponseFormat)!
                : TResponse.Fail(IdempotencyErrors.KeyReused);
        }

        var response = await next(cancellationToken);

        if (response.IsSuccess)
        {
            await store.SaveResponseAsync(
                userId, key, JsonSerializer.Serialize(response, ResponseFormat), cancellationToken);
        }

        return response;
    }

    private static string Fingerprint(TRequest request)
    {
        var content = JsonSerializer.SerializeToUtf8Bytes(new { Request = typeof(TRequest).Name, Content = request });
        return Convert.ToHexStringLower(SHA256.HashData(content));
    }
}
