using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Mizan.UseCases;

namespace Mizan.Hosting.Security;

/// <summary>Takes the user from the validated access token of the current request.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid Id => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(TokenClaims.UserId), out var id)
        ? id
        : throw new InvalidOperationException("The request is not authenticated. Is the endpoint missing RequireAuthorization?");
}
