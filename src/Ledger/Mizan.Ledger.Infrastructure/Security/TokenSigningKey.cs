using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Mizan.Ledger.Infrastructure.Security;

/// <summary>
/// The pair of keys behind the tokens. Everybody may know the public one, with which a token can be checked.
/// The private one, with which a token can be issued, never leaves this service.
/// </summary>
public sealed class TokenSigningKey : IDisposable
{
    private readonly ECDsa _pair;

    public TokenSigningKey(IOptions<TokenSigningOptions> options)
    {
        _pair = Read(options.Value.SigningKey);

        var point = _pair.ExportParameters(includePrivateParameters: false).Q;
        PublicKey = new JsonWebKey
        {
            Kty = JsonWebAlgorithmsKeyTypes.EllipticCurve,
            Crv = JsonWebKeyECTypes.P256,
            X = Base64UrlEncoder.Encode(point.X),
            Y = Base64UrlEncoder.Encode(point.Y),
            Alg = SecurityAlgorithms.EcdsaSha256,
            Use = JsonWebKeyUseNames.Sig,
        };
        PublicKey.KeyId = Base64UrlEncoder.Encode(PublicKey.ComputeJwkThumbprint());

        Credentials = new SigningCredentials(
            new ECDsaSecurityKey(_pair) { KeyId = PublicKey.KeyId }, SecurityAlgorithms.EcdsaSha256);
    }

    public JsonWebKey PublicKey { get; }

    internal SigningCredentials Credentials { get; }

    public void Dispose() => _pair.Dispose();

    /// <summary>Somebody has to notice a wrong key when the service starts, not when the first customer signs in.</summary>
    internal static bool IsUsable(string key)
    {
        try
        {
            using var pair = Read(key);
            return pair.KeySize == 256;
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            return false;
        }
    }

    private static ECDsa Read(string key)
    {
        var pair = ECDsa.Create();
        pair.ImportPkcs8PrivateKey(Convert.FromBase64String(key), out _);
        return pair;
    }
}
