using System.Security.Claims;
using Mizan.Application.Abstractions.Security;
using Mizan.Infrastructure.Security;

namespace Mizan.Api.Security;

/// <summary>Takes the user from the validated access token of the current request.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid Id => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(TokenClaims.UserId), out var id)
        ? id
        : throw new InvalidOperationException("The request is not authenticated. Is the endpoint missing RequireAuthorization?");
}
