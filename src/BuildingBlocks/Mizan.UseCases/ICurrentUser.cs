namespace Mizan.UseCases;

/// <summary>Whoever sent the request that is being handled.</summary>
public interface ICurrentUser
{
    Guid Id { get; }
}
