using System.Security.Cryptography;

namespace Mizan.Testing;

/// <summary>A key to sign tokens with that exists only while the tests run.</summary>
public static class TestKey
{
    public static string New()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return Convert.ToBase64String(key.ExportPkcs8PrivateKey());
    }
}
