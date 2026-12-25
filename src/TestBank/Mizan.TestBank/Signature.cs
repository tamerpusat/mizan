using System.Security.Cryptography;
using System.Text;

namespace Mizan.TestBank;

public static class Signature
{
    public static string Of(byte[] content, string secret) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), content));
}
