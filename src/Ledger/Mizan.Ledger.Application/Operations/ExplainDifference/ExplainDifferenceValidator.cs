using FluentValidation;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Operations.ExplainDifference;

internal sealed class ExplainDifferenceValidator : AbstractValidator<ExplainDifferenceCommand>
{
    public ExplainDifferenceValidator() =>
        RuleFor(command => command.Note)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError("Note.Required", "Say what you have found out.")
            .MaximumLength(500).WithError("Note.TooLong", "The note can have at most 500 characters.");
}
