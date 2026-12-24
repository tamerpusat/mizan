using Mizan.Ledger.Domain.Users;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Auth.Register;

internal sealed class RegisterHandler(
    IUserRepository users, IPasswordHasher passwordHasher, ITokenIssuer tokenIssuer, TimeProvider clock)
    : ICommandHandler<RegisterCommand, AuthenticatedUser>
{
    public async Task<Result<AuthenticatedUser>> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var user = User.Register(
            new EmailAddress(command.Email),
            command.FullName,
            passwordHasher.Hash(command.Password),
            UserRole.Customer,
            clock.GetUtcNow());

        return await users.TryAddAsync(user, cancellationToken)
            ? AuthenticatedUser.From(user, tokenIssuer.Issue(user))
            : UserErrors.EmailTaken;
    }
}
