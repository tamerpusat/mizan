using System.Net.Http.Json;
using Mizan.Ledger.Application.Payments;

namespace Mizan.Ledger.IntegrationTests.Infrastructure;

internal static class Receipts
{
    public static async Task<TransactionReceipt> ReadReceiptAsync(this HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<TransactionReceipt>(TestContext.Current.CancellationToken))!;
    }
}
