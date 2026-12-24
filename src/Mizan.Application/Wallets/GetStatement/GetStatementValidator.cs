using FluentValidation;
using Mizan.Application.Validation;

namespace Mizan.Application.Wallets.GetStatement;

internal sealed class GetStatementValidator : AbstractValidator<GetStatementQuery>
{
    public GetStatementValidator() => RuleFor(query => query.Limit).ValidPageSize();
}
