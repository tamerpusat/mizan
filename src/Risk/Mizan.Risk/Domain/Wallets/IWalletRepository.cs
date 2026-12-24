namespace Mizan.Risk.Domain.Wallets;

internal interface IWalletRepository
{
    /// <summary>
    /// Writes down what two wallets have done. Until the transaction ends, nobody else can write anything about them or
    /// decide about their cases.
    /// </summary>
    /// <param name="transfer">What has happened.</param>
    /// <param name="largeAmount">What is a lot of money in this currency.</param>
    /// <param name="almostLargeAmount">From where on an amount is suspiciously close to it.</param>
    /// <param name="cancellationToken">Stops waiting for the database.</param>
    /// <returns>What both wallets have done lately, including the transfer.</returns>
    Task<IReadOnlyList<WalletActivity>> RecordAsync(
        Transfer transfer, decimal largeAmount, decimal almostLargeAmount, CancellationToken cancellationToken);
}
