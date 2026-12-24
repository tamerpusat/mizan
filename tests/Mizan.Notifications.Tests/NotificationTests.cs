namespace Mizan.Notifications.Tests;

public sealed class NotificationTests(NotificationsApi api) : IClassFixture<NotificationsApi>
{
    private const string Deposit = "ledger.events.money-deposited.v1";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Messages can overtake each other. What counts is when something happened.</summary>
    [Fact]
    public async Task The_latest_twenty_come_first_however_late_the_others_arrive()
    {
        var customer = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        foreach (var amount in Enumerable.Range(1, 25).Reverse())
        {
            await api.ReceiveAsync(Deposit, DepositOf(amount, customer), now.AddMinutes(amount));
        }

        // The oldest of all comes last, and a notification for somebody else after it shows that it has arrived.
        var witness = Guid.NewGuid();
        await api.ReceiveAsync(Deposit, DepositOf(1, witness), now.AddMinutes(30));
        await Eventually.GetAsync(() => api.GetNotificationsAsync(witness), items => items.Count > 0);

        (await api.GetNotificationsAsync(customer)).Select(item => item.Amount)
            .ShouldBe(Enumerable.Range(6, 20).Reverse().Select(amount => (decimal?)amount));
    }

    [Fact]
    public async Task Nobody_sees_what_others_are_told()
    {
        var customer = Guid.NewGuid();
        await api.ReceiveAsync(Deposit, DepositOf(10, customer));
        await Eventually.GetAsync(() => api.GetNotificationsAsync(customer), items => items.Count > 0);

        (await api.GetNotificationsAsync(Guid.NewGuid())).ShouldBeEmpty();
    }

    [Fact]
    public void Nothing_can_be_read_without_signing_in() =>
        api.Services.GetEndpointsWithoutSignIn().ShouldBe(["/health/live", "/health/ready"], ignoreOrder: true);

    [Fact]
    public async Task Only_tokens_of_the_known_issuer_are_accepted()
    {
        await using var stranger = new TestIssuer();
        await stranger.InitializeAsync();
        var client = api.CreateClientWith(stranger.TokenFor(Guid.NewGuid(), "Customer"));

        var response = await client.GetAsync("/api/v1/notifications", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static string DepositOf(decimal amount, Guid ownerId) =>
        $$"""{ "amount": {{amount}}, "currency": "TRY", "to": { "ownerId": "{{ownerId}}" } }""";
}
