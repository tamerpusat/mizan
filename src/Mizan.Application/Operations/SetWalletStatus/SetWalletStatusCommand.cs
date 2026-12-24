using Mizan.Application.Abstractions.Messaging;
using Mizan.Domain.Wallets;

namespace Mizan.Application.Operations.SetWalletStatus;

public sealed record SetWalletStatusCommand(string WalletNumber, WalletStatus Status) : ICommand;
