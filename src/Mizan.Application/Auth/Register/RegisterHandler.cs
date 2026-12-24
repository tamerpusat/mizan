using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.Domain.Users;
using Mizan.SharedKernel;

namespace Mizan.Application.Auth.Register;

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
