using System.Net.Http.Json;
using Mizan.Notifications.Application.GetNotifications;

[assembly: AssemblyFixture(typeof(PostgresServer))]
[assembly: AssemblyFixture(typeof(BrokerServer))]
[assembly: AssemblyFixture(typeof(TestIssuer))]

namespace Mizan.Notifications.Tests;

public sealed class NotificationsApi(PostgresServer postgres, BrokerServer rabbit, TestIssuer issuer)
    : ServiceUnderTest<Program>("notifications", postgres, rabbit, issuer)
{
    internal async Task<List<NotificationItem>> GetNotificationsAsync(Guid userId) =>
        (await CreateClientFor(userId).GetFromJsonAsync<List<NotificationItem>>(
            "/api/v1/notifications", TestContext.Current.CancellationToken))!;
}
