using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.SetWalletStatus;

public sealed record SetWalletStatusCommand(string WalletNumber, WalletStatus Status) : ICommand;
