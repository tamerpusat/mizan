using FluentValidation;

namespace Mizan.Application.Payments.DepositMoney;

internal sealed class DepositMoneyValidator : AbstractValidator<DepositMoneyCommand>
{
    public DepositMoneyValidator()
    {
        RuleFor(command => command.Amount).ValidAmount();
        RuleFor(command => command.IdempotencyKey).ValidIdempotencyKey();
    }
}
