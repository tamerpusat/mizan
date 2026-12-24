namespace Mizan.Application.Abstractions.Security;

/// <summary>Whoever sent the request that is being handled.</summary>
public interface ICurrentUser
{
    Guid Id { get; }
}
