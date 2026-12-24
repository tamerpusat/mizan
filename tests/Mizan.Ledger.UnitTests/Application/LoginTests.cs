using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Application.Auth.Login;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.UnitTests.Domain;
using NSubstitute;

namespace Mizan.Ledger.UnitTests.Application;

public sealed class LoginTests : IDisposable
{
    private readonly ApplicationFixture _app = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Correct_password_gives_a_token()
    {
        GivenUser("ayse@example.com");
        _app.PasswordHasher.Verify("correct horse", "hash").Returns(true);

        var result = await _app.Sender.Send(new LoginQuery(" Ayse@Example.com", "correct horse"), Cancellation);

        result.Value.AccessToken.ShouldBe("token");
        result.Value.FullName.ShouldBe("Ayşe Yılmaz");
    }

    [Fact]
    public async Task Wrong_password_and_unknown_address_cannot_be_told_apart()
    {
        GivenUser("ayse@example.com");

        var wrongPassword = await _app.Sender.Send(new LoginQuery("ayse@example.com", "guess"), Cancellation);
        var unknownAddress = await _app.Sender.Send(new LoginQuery("nobody@example.com", "guess"), Cancellation);

        wrongPassword.Error.ShouldBe(UserErrors.InvalidCredentials);
        unknownAddress.Error.ShouldBe(UserErrors.InvalidCredentials);

        // Neither by the message nor by the time it takes: both paths hash the password once.
        _app.PasswordHasher.Received(1).Verify("guess", "hash");
        _app.PasswordHasher.Received(1).Hash("guess");
    }

    public void Dispose() => _app.Dispose();

    private void GivenUser(string email)
    {
        var address = new EmailAddress(email);
        _app.Users.FindByEmailAsync(address, Arg.Any<CancellationToken>())
            .Returns(User.Register(address, "Ayşe Yılmaz", "hash", UserRole.Customer, TestData.Now));
    }
}
