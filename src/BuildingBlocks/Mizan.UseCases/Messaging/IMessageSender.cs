namespace Mizan.UseCases.Messaging;

public interface IMessageSender
{
    /// <summary>
    /// The message is sent if the running transaction is committed, and only then. Neither a broker that is away nor
    /// a crash right after the commit can change that.
    /// </summary>
    /// <param name="message">A class with a <see cref="MessageNameAttribute"/>.</param>
    /// <param name="context">What its receivers get to know about it.</param>
    void Send(object message, MessageContext context);
}
