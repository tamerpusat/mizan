namespace Mizan.Infrastructure.Security;

/// <summary>The claims in an access token. Written by the issuer, read by the API.</summary>
public static class TokenClaims
{
    public const string UserId = "sub";
    public const string Role = "role";
}
