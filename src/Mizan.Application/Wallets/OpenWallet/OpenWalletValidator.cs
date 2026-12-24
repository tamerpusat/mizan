using FluentValidation;
using Mizan.Application.Validation;
using Mizan.Domain.Ledger;

namespace Mizan.Application.Wallets.OpenWallet;

internal sealed class OpenWalletValidator : AbstractValidator<OpenWalletCommand>
{
    public OpenWalletValidator() =>
        RuleFor(command => command.Currency)
            .Must(code => Currency.FromCode(code).IsSuccess)
            .WithError("Currency.NotOffered", $"Choose one of these currencies: {string.Join(", ", Currency.Supported)}.");
}
