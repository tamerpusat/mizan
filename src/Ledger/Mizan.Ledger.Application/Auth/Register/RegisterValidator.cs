using FluentValidation;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Auth.Register;

internal sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(command => command.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError("Email.Required", "Enter your email address.")
            .MaximumLength(254).WithError("Email.TooLong", "The email address is too long.")
            .EmailAddress().WithError("Email.Invalid", "Enter a valid email address.");

        RuleFor(command => command.FullName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError("FullName.Required", "Enter your full name.")
            .MaximumLength(100).WithError("FullName.TooLong", "The name can have at most 100 characters.");

        // Length is what makes a password strong. Rules such as "one symbol" mostly make it predictable.
        RuleFor(command => command.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError("NewPassword.Required", "Choose a password.")
            .Length(10, 128)
            .WithError("NewPassword.WrongLength", "The password must have between 10 and 128 characters.");
    }
}
