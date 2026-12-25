using Mizan.Banking.Domain.TopUps;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

/// <summary>Listens to what the bank reports about the money that customers have paid.</summary>
internal sealed class PaymentOutcomeHandler(ITopUpRepository topUps, BankTiming timing, TimeProvider clock)
    : IMessageHandler<PaymentSucceeded>, IMessageHandler<PaymentFailed>
{
    public Task HandleAsync(PaymentSucceeded message, MessageContext context, CancellationToken cancellationToken) =>
        LearnAsync(message.Reference, PaymentState.Paid, cancellationToken);

    public Task HandleAsync(PaymentFailed message, MessageContext context, CancellationToken cancellationToken) =>
        LearnAsync(message.Reference, PaymentState.Failed, cancellationToken);

    private async Task LearnAsync(Guid reference, PaymentState state, CancellationToken cancellationToken)
    {
        var topUp = await topUps.GetForUpdateAsync(reference, cancellationToken)
            ?? throw new InvalidOperationException($"The bank reports about {reference}, for which nobody was asked to pay.");

        topUp.Learn(state, clock.GetUtcNow(), timing.Patience);
        await topUps.UpdateAsync(topUp, cancellationToken);
    }
}
