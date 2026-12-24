using Mizan.Ledger.Application.Auth;

namespace Mizan.Ledger.Application.Auth;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}
