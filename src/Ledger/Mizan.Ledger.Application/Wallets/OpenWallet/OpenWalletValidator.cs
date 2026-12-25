using FluentValidation;
using Mizan.SharedKernel;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Wallets.OpenWallet;

internal sealed class OpenWalletValidator : AbstractValidator<OpenWalletCommand>
{
    public OpenWalletValidator() =>
        RuleFor(command => command.Currency)
            .Must(code => Currency.FromCode(code).IsSuccess)
            .WithError("Currency.NotOffered", $"Choose one of these currencies: {string.Join(", ", Currency.Supported)}.");
}
