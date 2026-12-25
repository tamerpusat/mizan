using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Mizan.Banking.Infrastructure;

namespace Mizan.Banking.Tests.Infrastructure;

public sealed class WebhookSignatureTests
{
    private const string Report = """{"id":"0198c5a0-0000-7000-8000-000000000001","type":"transfer.executed"}""";

    /// <summary>
    /// Not made by any code in here:
    /// printf '%s' '1767225600.{"id":…}' | openssl dgst -sha256 -hmac 'secret of the tests'
    /// </summary>
    private const string Genuine = "t=1767225600,v1=02969df72d40bf4ce94e4c7b66eaae0d1b0d6cb224f5068301625c2934148be6";

    private static readonly DateTimeOffset SignedAt = DateTimeOffset.FromUnixTimeSeconds(1767225600);

    [Fact]
    public void What_the_bank_has_signed_is_genuine() => IsGenuine(Genuine).ShouldBeTrue();

    [Fact]
    public void What_somebody_has_changed_is_not() =>
        IsGenuine(Genuine, Report.Replace("executed", "rejected", StringComparison.Ordinal)).ShouldBeFalse();

    [Fact]
    public void What_somebody_else_has_signed_is_not() => IsGenuine(Genuine, secret: "another secret").ShouldBeFalse();

    /// <summary>The clocks of two computers are never quite the same.</summary>
    [Theory]
    [InlineData(-300, true)]
    [InlineData(-301, false)]
    [InlineData(300, true)]
    [InlineData(301, false)]
    public void What_was_overheard_cannot_be_used_for_long(int secondsLater, bool isGenuine) =>
        IsGenuine(Genuine, now: SignedAt.AddSeconds(secondsLater)).ShouldBe(isGenuine);

    [Fact]
    public void The_time_cannot_be_changed_either() =>
        IsGenuine(Genuine.Replace("1767225600", "1767225601", StringComparison.Ordinal)).ShouldBeFalse();

    /// <summary>For a while, a bank signs with the old secret and with the new one.</summary>
    [Fact]
    public void One_good_signature_is_enough() =>
        IsGenuine(Genuine.Replace("v1=", "v1=0000,v1=", StringComparison.Ordinal)).ShouldBeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("t=1767225600")]
    [InlineData("v1=02969df72d40bf4ce94e4c7b66eaae0d1b0d6cb224f5068301625c2934148be6")]
    [InlineData("t=,v1=")]
    [InlineData("t=99999999999999999999,v1=00")]
    [InlineData("t=1767225600,v1=02969df7")]
    [InlineData("t=1767225600,v1=🙂")]
    [InlineData("=,=,=")]
    public void Garbage_is_not(string? header) => IsGenuine(header).ShouldBeFalse();

    private static bool IsGenuine(
        string? header, string report = Report, string secret = "secret of the tests", DateTimeOffset? now = null)
    {
        var options = Options.Create(new BankOptions { WebhookSecret = secret });
        return new WebhookSignature(options, new FakeTimeProvider(now ?? SignedAt))
            .IsGenuine(header, Encoding.UTF8.GetBytes(report));
    }
}
