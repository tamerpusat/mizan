using Mizan.Ledger.Domain.Users;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Auth.Login;

internal sealed class LoginHandler(IUserRepository users, IPasswordHasher passwordHasher, ITokenIssuer tokenIssuer)
    : IQueryHandler<LoginQuery, AuthenticatedUser>
{
    public async Task<Result<AuthenticatedUser>> Handle(LoginQuery query, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(new EmailAddress(query.Email), cancellationToken);

        if (user is null)
        {
            // Hashing is slow on purpose. Without this, a fast reply would reveal that the address is unknown.
            passwordHasher.Hash(query.Password);
            return UserErrors.InvalidCredentials;
        }

        return passwordHasher.Verify(query.Password, user.PasswordHash)
            ? AuthenticatedUser.From(user, tokenIssuer.Issue(user))
            : UserErrors.InvalidCredentials;
    }
}
