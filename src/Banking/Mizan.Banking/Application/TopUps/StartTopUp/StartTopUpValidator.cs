using FluentValidation;
using Mizan.UseCases.Validation;

namespace Mizan.Banking.Application.TopUps.StartTopUp;

internal sealed class StartTopUpValidator : AbstractValidator<StartTopUpCommand>
{
    public StartTopUpValidator() => RuleFor(command => command.Amount).ValidAmount();
}
