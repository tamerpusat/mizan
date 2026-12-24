using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Domain.Rules;

/// <summary>Looks for one pattern in what a wallet has done lately.</summary>
internal interface IRule
{
    Finding? Check(WalletActivity activity);
}
