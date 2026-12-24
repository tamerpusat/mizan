using Microsoft.Extensions.Options;
using Mizan.Hosting.Security;
using Mizan.Ledger.Infrastructure.Security;

namespace Mizan.Ledger.Api.Endpoints;

/// <summary>
/// Tells the other services how to check a token, in the way that OpenID Connect defines. To them it makes no
/// difference whether this service issues the tokens or a product such as Keycloak.
/// </summary>
internal static class DiscoveryEndpoints
{
    private const string Keys = "/.well-known/jwks.json";

    public static void MapDiscovery(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty).AllowAnonymous().ExcludeFromDescription();

        group.MapGet("/.well-known/openid-configuration", (HttpRequest request, IOptions<TokenOptions> tokens) =>
            new Dictionary<string, object>
            {
                ["issuer"] = tokens.Value.Issuer,
                ["jwks_uri"] = $"{request.Scheme}://{request.Host}{Keys}",
            });

        group.MapGet(Keys, (TokenSigningKey key) => new { Keys = new[] { PublicKey.From(key.PublicKey) } });
    }

    private sealed record PublicKey(string Kid, string Kty, string Crv, string X, string Y, string Alg, string Use)
    {
        public static PublicKey From(Microsoft.IdentityModel.Tokens.JsonWebKey key) =>
            new(key.KeyId, key.Kty, key.Crv, key.X, key.Y, key.Alg, key.Use);
    }
}
