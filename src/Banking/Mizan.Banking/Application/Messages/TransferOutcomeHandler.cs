using Mizan.Banking.Domain.Payouts;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

/// <summary>Listens to what the bank reports about the money that it has to pay out.</summary>
internal sealed class TransferOutcomeHandler(IPayoutRepository payouts, BankTiming timing, TimeProvider clock)
    : IMessageHandler<TransferExecuted>, IMessageHandler<TransferRejected>
{
    public Task HandleAsync(TransferExecuted message, MessageContext context, CancellationToken cancellationToken) =>
        LearnAsync(message.Reference, new BankAnswer(PayoutStatus.Completed), cancellationToken);

    public Task HandleAsync(TransferRejected message, MessageContext context, CancellationToken cancellationToken) =>
        LearnAsync(
            message.Reference,
            new BankAnswer(PayoutStatus.Rejected, ReasonCode.Meaning(message.Reason)),
            cancellationToken);

    private async Task LearnAsync(Guid reference, BankAnswer answer, CancellationToken cancellationToken)
    {
        var payout = await payouts.GetForUpdateAsync(reference, cancellationToken)
            ?? throw new InvalidOperationException($"The bank reports about {reference}, which nobody has ordered.");

        payout.Learn(answer, clock.GetUtcNow(), timing.Patience);
        await payouts.UpdateAsync(payout, cancellationToken);
    }
}
