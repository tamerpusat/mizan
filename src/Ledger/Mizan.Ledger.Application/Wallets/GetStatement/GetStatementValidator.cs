using FluentValidation;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Wallets.GetStatement;

internal sealed class GetStatementValidator : AbstractValidator<GetStatementQuery>
{
    public GetStatementValidator() => RuleFor(query => query.Limit).ValidPageSize();
}
