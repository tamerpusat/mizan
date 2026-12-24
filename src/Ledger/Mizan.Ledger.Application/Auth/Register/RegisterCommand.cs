using Mizan.UseCases;

namespace Mizan.Ledger.Application.Auth.Register;

public sealed record RegisterCommand(string Email, string FullName, string Password) : ICommand<AuthenticatedUser>;
