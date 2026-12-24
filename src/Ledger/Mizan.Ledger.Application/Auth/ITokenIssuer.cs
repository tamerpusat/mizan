using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Domain.Users;

namespace Mizan.Ledger.Application.Auth;

public interface ITokenIssuer
{
    AccessToken Issue(User user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
