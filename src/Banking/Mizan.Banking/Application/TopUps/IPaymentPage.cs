using Mizan.Banking.Domain.TopUps;

namespace Mizan.Banking.Application.TopUps;

internal interface IPaymentPage
{
    /// <summary>
    /// Where the customer can pay this. Everything that the bank has to know stands in the address, and is signed. So the
    /// bank need not be asked before, and nobody can change the amount.
    /// </summary>
    string AddressFor(TopUp topUp);
}
