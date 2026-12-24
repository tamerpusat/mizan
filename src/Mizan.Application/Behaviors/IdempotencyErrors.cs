using Mizan.SharedKernel;

namespace Mizan.Application.Behaviors;

public static class IdempotencyErrors
{
    public static readonly Error KeyReused = Error.Conflict(
        "Idempotency.KeyReused", "This idempotency key has already been used for a different request.");
}
