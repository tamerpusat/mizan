namespace Mizan.Risk.Domain.Wallets;

internal interface IWalletRepository
{
    /// <summary>
    /// Writes down what one or two wallets have done. Until the transaction ends, nobody else can write anything about
    /// them or decide about their cases.
    /// </summary>
    /// <param name="payment">What has happened.</param>
    /// <param name="largeAmount">What is a lot of money in this currency.</param>
    /// <param name="almostLargeAmount">From where on an amount is suspiciously close to it.</param>
    /// <param name="cancellationToken">Stops waiting for the database.</param>
    /// <returns>What each of the wallets has done lately, including the payment.</returns>
    Task<IReadOnlyList<WalletActivity>> RecordAsync(
        Payment payment, decimal largeAmount, decimal almostLargeAmount, CancellationToken cancellationToken);
}
