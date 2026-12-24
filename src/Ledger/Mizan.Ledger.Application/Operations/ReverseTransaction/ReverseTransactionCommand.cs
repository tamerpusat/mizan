using Mizan.Ledger.Application.Payments;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.ReverseTransaction;

public sealed record ReverseTransactionCommand(Guid TransactionId, string Reason) : ICommand<TransactionReceipt>;
