using System.Net.Http.Json;
using System.Text.Json;
using Mizan.Application.Payments;

namespace Mizan.IntegrationTests.Infrastructure;

internal static class HttpAssertions
{
    public static async Task ShouldBeRefusedAsync(
        this HttpResponseMessage response, HttpStatusCode status, string errorCode)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        (await response.ReadErrorCodeAsync()).ShouldBe(errorCode);
    }

    public static async Task<string?> ReadErrorCodeAsync(this HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("code").GetString();
    }

    public static async Task<TransactionReceipt> ReadReceiptAsync(this HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<TransactionReceipt>(TestContext.Current.CancellationToken))!;
    }
}
