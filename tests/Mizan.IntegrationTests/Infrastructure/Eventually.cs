namespace Mizan.IntegrationTests.Infrastructure;

internal static class Eventually
{
    /// <summary>Waits for something that happens in the background. Polls, so it takes no longer than needed.</summary>
    public static async Task<T> GetAsync<T>(Func<Task<T>> read, Func<T, bool> isReady)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            var value = await read();
            if (isReady(value))
            {
                return value;
            }

            DateTime.UtcNow.ShouldBeLessThan(deadline, "The expected change did not happen in time.");
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }
    }
}
