using Mizan.Domain.Users;

namespace Mizan.Application.Abstractions.Security;

public interface ITokenIssuer
{
    AccessToken Issue(User user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
