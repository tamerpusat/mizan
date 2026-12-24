using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Users;

public static class UserErrors
{
    public static readonly Error EmailTaken =
        Error.Conflict("User.EmailTaken", "An account with this email address already exists.");

    /// <summary>Deliberately does not say which of the two was wrong.</summary>
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("User.InvalidCredentials", "The email address or password is incorrect.");
}
