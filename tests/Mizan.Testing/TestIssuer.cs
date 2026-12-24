using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Mizan.Hosting.Security;

namespace Mizan.Testing;

/// <summary>
/// Issues access tokens in place of the ledger. A service finds the key to check them with in the same way, by asking.
/// </summary>
public sealed class TestIssuer : IAsyncLifetime
{
    private static readonly TokenOptions Usual = new();

    private readonly ECDsaSecurityKey _key =
        new(ECDsa.Create(ECCurve.NamedCurves.nistP256)) { KeyId = Guid.NewGuid().ToString() };

    private WebApplication? _app;

    public string MetadataAddress => $"{_app!.Urls.Single()}/.well-known/openid-configuration";

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        _app = builder.Build();
        _app.MapGet("/.well-known/openid-configuration", (HttpRequest request) =>
            new { issuer = Usual.Issuer, jwks_uri = $"http://{request.Host}/keys" });
        _app.MapGet("/keys", () =>
        {
            var point = _key.ECDsa.ExportParameters(includePrivateParameters: false).Q;
            var (x, y) = (Base64UrlEncoder.Encode(point.X), Base64UrlEncoder.Encode(point.Y));
            return new { keys = new[] { new { kid = _key.KeyId, kty = "EC", crv = "P-256", x, y } } };
        });
        await _app.StartAsync();
    }

    public string TokenFor(Guid userId, string role) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Usual.Issuer,
        Audience = Usual.Audience,
        Claims = new Dictionary<string, object> { [TokenClaims.UserId] = userId.ToString(), [TokenClaims.Role] = role },
        SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.EcdsaSha256),
    });

    public async ValueTask DisposeAsync()
    {
        _key.ECDsa.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
