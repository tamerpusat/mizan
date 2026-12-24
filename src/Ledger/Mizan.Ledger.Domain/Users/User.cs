using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Users;

public sealed class User : AggregateRoot
{
    private User(
        Guid id,
        EmailAddress email,
        string fullName,
        string passwordHash,
        UserRole role,
        DateTimeOffset registeredAt)
        : base(id)
    {
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
        Role = role;
        RegisteredAt = registeredAt;
    }

    public EmailAddress Email { get; }

    public string FullName { get; }

    public string PasswordHash { get; }

    public UserRole Role { get; }

    public DateTimeOffset RegisteredAt { get; }

    public static User Register(
        EmailAddress email, string fullName, string passwordHash, UserRole role, DateTimeOffset now) =>
        new(Guid.CreateVersion7(now), email, fullName.Trim(), passwordHash, role, now);

    /// <summary>Rebuilds a stored user.</summary>
    public static User Restore(
        Guid id,
        EmailAddress email,
        string fullName,
        string passwordHash,
        UserRole role,
        DateTimeOffset registeredAt) =>
        new(id, email, fullName, passwordHash, role, registeredAt);
}
