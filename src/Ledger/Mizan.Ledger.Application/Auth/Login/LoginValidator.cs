using FluentValidation;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Auth.Login;

internal sealed class LoginValidator : AbstractValidator<LoginQuery>
{
    public LoginValidator()
    {
        RuleFor(query => query.Email).NotEmpty().WithError("Email.Required", "Enter your email address.");
        RuleFor(query => query.Password).NotEmpty().WithError("Password.Required", "Enter your password.");
    }
}
