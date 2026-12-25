namespace Mizan.UseCases.Messaging;

/// <summary>For messages that do not come from another service, such as what a bank reports over HTTP.</summary>
public interface IInbox
{
    /// <summary>
    /// Stores the message, unless it is already there. It is handled a moment later, and as often as it takes. So whoever
    /// has sent it gets an answer at once, and need not send it again only because something is wrong on this side.
    /// </summary>
    /// <param name="name">Under which name a handler waits for it.</param>
    /// <param name="payload">What the message says, as JSON.</param>
    /// <param name="context">What the handler gets to know about it.</param>
    /// <param name="cancellationToken">Stops waiting for the database.</param>
    Task ReceiveAsync(string name, string payload, MessageContext context, CancellationToken cancellationToken);
}
