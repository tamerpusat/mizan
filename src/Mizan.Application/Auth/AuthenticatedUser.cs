using Mizan.Application.Abstractions.Security;
using Mizan.Domain.Users;

namespace Mizan.Application.Auth;

/// <summary>What a client needs to act on behalf of a user.</summary>
public sealed record AuthenticatedUser(
    Guid UserId, string Email, string FullName, string Role, string AccessToken, DateTimeOffset ExpiresAt)
{
    internal static AuthenticatedUser From(User user, AccessToken token) =>
        new(user.Id, user.Email.Value, user.FullName, user.Role.ToString(), token.Value, token.ExpiresAt);
}
