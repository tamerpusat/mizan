namespace Mizan.Api.Security;

internal static class Policies
{
    /// <summary>Only back-office staff.</summary>
    public const string Operator = "Operator";

    /// <summary>Slows down password guessing.</summary>
    public const string AuthRateLimit = "Auth";
}
