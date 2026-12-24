namespace Mizan.Hosting.Security;

/// <summary>What an access token says about its user. Written by whoever issues it, read by every service.</summary>
public static class TokenClaims
{
    public const string UserId = "sub";
    public const string Role = "role";

    /// <summary>The value of <see cref="Role"/> for back-office staff.</summary>
    public const string Operator = "Operator";
}
