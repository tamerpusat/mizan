namespace Mizan.Banking.Application;

/// <summary>Takes one matter after the other to the bank.</summary>
internal interface IBankDesk
{
    /// <returns>False if there is nothing to do at the moment.</returns>
    Task<bool> ServeNextAsync(CancellationToken cancellationToken);
}
