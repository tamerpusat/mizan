using FluentValidation;
using Mizan.Ledger.Domain.Transactions;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Payments.WithdrawMoney;

internal sealed class WithdrawMoneyValidator : AbstractValidator<WithdrawMoneyCommand>
{
    public WithdrawMoneyValidator()
    {
        RuleFor(command => command.Amount).ValidAmount();
        RuleFor(command => command.IdempotencyKey).ValidIdempotencyKey();
        RuleFor(command => command.Iban).Must(iban => Iban.Parse(iban).IsSuccess).WithError(LedgerErrors.InvalidIban);
    }
}
