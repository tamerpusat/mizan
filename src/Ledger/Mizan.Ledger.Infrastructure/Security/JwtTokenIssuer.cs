using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Mizan.Hosting.Security;
using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Domain.Users;

namespace Mizan.Ledger.Infrastructure.Security;

internal sealed class JwtTokenIssuer(
    IOptions<TokenOptions> tokens, IOptions<TokenSigningOptions> signing, TokenSigningKey key, TimeProvider clock)
    : ITokenIssuer
{
    public AccessToken Issue(User user)
    {
        var now = clock.GetUtcNow();
        var expiresAt = now + signing.Value.Lifetime;

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = tokens.Value.Issuer,
            Audience = tokens.Value.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(TokenClaims.UserId, user.Id.ToString()),
                new Claim(TokenClaims.Role, user.Role == UserRole.Operator ? TokenClaims.Operator : user.Role.ToString()),
            ]),
            SigningCredentials = key.Credentials,
        });

        return new AccessToken(token, expiresAt);
    }
}
