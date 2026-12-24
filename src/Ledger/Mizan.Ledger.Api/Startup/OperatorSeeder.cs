using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Domain.Users;

namespace Mizan.Ledger.Api.Startup;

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

internal static class OperatorSeeding
{
    public static async Task SeedOperatorAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OperatorSeeder>().SeedAsync(CancellationToken.None);
    }
}
