using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Mizan.Application.Abstractions.Security;

namespace Mizan.Infrastructure.Security;

/// <summary>
/// PBKDF2 with HMAC-SHA512 as implemented by ASP.NET Core Identity. Its hashes start with a format
/// marker, the iteration count and the salt, so the cost can be raised later without breaking old hashes.
/// </summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    // The OWASP recommendation for PBKDF2-HMAC-SHA512.
    private const int Iterations = 210_000;

    private static readonly object NoUser = new();

    private readonly PasswordHasher<object> _inner =
        new(Options.Create(new PasswordHasherOptions { IterationCount = Iterations }));

    public string Hash(string password) => _inner.HashPassword(NoUser, password);

    public bool Verify(string password, string hash) =>
        _inner.VerifyHashedPassword(NoUser, hash, password) != PasswordVerificationResult.Failed;
}
