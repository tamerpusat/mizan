using FluentValidation;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Operations.ReverseTransaction;

internal sealed class ReverseTransactionValidator : AbstractValidator<ReverseTransactionCommand>
{
    public ReverseTransactionValidator() =>
        RuleFor(command => command.Reason)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError("Reason.Required", "Say why the transaction is being reversed.")
            .MaximumLength(140).WithError("Reason.TooLong", "The reason can have at most 140 characters.");
}
