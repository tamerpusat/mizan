using Mizan.Application.Abstractions.Messaging;

namespace Mizan.Application.Auth.Login;

/// <summary>A query, because it changes nothing: no transaction stays open while the password is verified.</summary>
public sealed record LoginQuery(string Email, string Password) : IQuery<AuthenticatedUser>;
