using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Payments;

namespace Mizan.Application.Operations.ReverseTransaction;

public sealed record ReverseTransactionCommand(Guid TransactionId, string Reason) : ICommand<TransactionReceipt>;
