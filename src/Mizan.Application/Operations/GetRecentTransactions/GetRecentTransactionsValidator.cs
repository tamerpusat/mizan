using FluentValidation;
using Mizan.Application.Validation;
using Mizan.Domain.Wallets;

namespace Mizan.Application.Operations.GetRecentTransactions;

internal sealed class GetRecentTransactionsValidator : AbstractValidator<GetRecentTransactionsQuery>
{
    public GetRecentTransactionsValidator()
    {
        RuleFor(query => query.Limit).ValidPageSize();

        RuleFor(query => query.WalletNumber)
            .Must(number => WalletNumber.Parse(number).IsSuccess)
            .When(query => query.WalletNumber is not null)
            .WithError(WalletErrors.InvalidNumber);
    }
}
