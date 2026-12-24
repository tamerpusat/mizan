using FluentValidation;
using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Operations.GetRecentTransactions;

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
