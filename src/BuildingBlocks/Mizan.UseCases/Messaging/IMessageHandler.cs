namespace Mizan.UseCases.Messaging;

/// <typeparam name="TMessage">A class with a <see cref="MessageNameAttribute"/>.</typeparam>
public interface IMessageHandler<in TMessage>
{
    /// <summary>
    /// What it writes to the database and what it sends is saved together with the note that the message has been
    /// handled. So all of that happens exactly once, however often the message is delivered.
    /// </summary>
    Task HandleAsync(TMessage message, MessageContext context, CancellationToken cancellationToken);
}
