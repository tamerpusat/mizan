using FluentValidation;
using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Payments.TransferMoney;

internal sealed class TransferMoneyValidator : AbstractValidator<TransferMoneyCommand>
{
    public TransferMoneyValidator()
    {
        RuleFor(command => command.Amount).ValidAmount();
        RuleFor(command => command.IdempotencyKey).ValidIdempotencyKey();

        RuleFor(command => command.DestinationWalletNumber)
            .Must(number => WalletNumber.Parse(number).IsSuccess)
            .WithError(WalletErrors.InvalidNumber);

        RuleFor(command => command.Description)
            .MaximumLength(140).WithError("Description.TooLong", "The description can have at most 140 characters.");
    }
}
