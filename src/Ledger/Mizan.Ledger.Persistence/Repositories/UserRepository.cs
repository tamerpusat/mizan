using Mizan.Database;
using Mizan.Ledger.Domain.Users;

namespace Mizan.Ledger.Persistence.Repositories;

internal sealed class UserRepository(DbSession session) : IUserRepository
{
    public async Task<bool> TryAddAsync(User user, CancellationToken cancellationToken)
    {
        var inserted = await session.ExecuteAsync(
            Sql.Users.Insert,
            new
            {
                user.Id,
                Email = user.Email.Value,
                user.FullName,
                user.PasswordHash,
                Role = user.Role.ToString(),
                user.RegisteredAt,
            },
            cancellationToken);

        return inserted == 1;
    }

    public async Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken)
    {
        var row = await session.QuerySingleOrDefaultAsync<UserRow>(
            Sql.Users.FindByEmail, new { Email = email.Value }, cancellationToken);

        return row is null
            ? null
            : User.Restore(
                row.Id, new EmailAddress(row.Email), row.FullName, row.PasswordHash, row.Role, row.RegisteredAt);
    }

    private sealed record UserRow(
        Guid Id, string Email, string FullName, string PasswordHash, UserRole Role, DateTimeOffset RegisteredAt);
}
