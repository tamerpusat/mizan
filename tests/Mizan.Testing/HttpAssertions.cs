using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Mizan.Testing;

public static class HttpAssertions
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
}
