using Mizan.Application.Abstractions.Messaging;

namespace Mizan.Application.Auth.Register;

public sealed record RegisterCommand(string Email, string FullName, string Password) : ICommand<AuthenticatedUser>;
