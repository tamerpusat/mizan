using Mizan.Application.Abstractions.Security;
using Mizan.Domain.Users;

namespace Mizan.Api.Startup;

/// <summary>
/// Creates the first back-office account from configuration, since registration only creates customers.
/// Does nothing when none is configured or when it already exists.
/// </summary>
internal sealed class OperatorSeeder(
    IUserRepository users, IPasswordHasher passwordHasher, IConfiguration configuration, TimeProvider clock)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var email = configuration["Operator:Email"];
        var password = configuration["Operator:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var user = User.Register(
            new EmailAddress(email),
            "Back Office",
            passwordHasher.Hash(password),
            UserRole.Operator,
            clock.GetUtcNow());

        await users.TryAddAsync(user, cancellationToken);
    }
}
