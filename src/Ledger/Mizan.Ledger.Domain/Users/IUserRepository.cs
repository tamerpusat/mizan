namespace Mizan.Ledger.Domain.Users;

public interface IUserRepository
{
    /// <returns>False if the email address is already registered.</returns>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken);

    Task<User> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken);
}
