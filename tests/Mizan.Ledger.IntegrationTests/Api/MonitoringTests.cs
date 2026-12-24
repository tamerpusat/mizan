using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using OpenTelemetry.Metrics;

namespace Mizan.Ledger.IntegrationTests.Api;

/// <summary>
/// The dashboard and the alerts are files that no compiler reads. When a measurement is renamed, they do not
/// break: the panel stays empty and the alert stays silent, which looks exactly like good news.
/// </summary>
public sealed partial class MonitoringTests(MonitoringTests.MonitoredApi api) : IClassFixture<MonitoringTests.MonitoredApi>
{
    private static readonly string Questions = string.Concat(
        new[] { "grafana/mizan.json", "prometheus/alerts.yaml" }
            .Select(file => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ops", file))));

    /// <summary>Labels that Prometheus and the alerts bring along.</summary>
    private static readonly string[] OtherLabels =
        ["le", "alertname", "alertstate", "severity", "service_name", "service_instance_id"];

    [Fact]
    public async Task The_dashboard_and_the_alerts_only_ask_for_what_the_application_reports()
    {
        var sender = await api.NewCustomerAsync(balance: 100);
        var recipient = await api.NewCustomerAsync();
        (await sender.TransferAsync(recipient, 10)).StatusCode.ShouldBe(HttpStatusCode.Created);
        await Eventually.GetAsync(recipient.GetNotificationsAsync, notifications => notifications.Count > 0);

        var reported = await Eventually.GetAsync(
            () => Task.FromResult(api.Report()), metrics => metrics.Any(metric => metric.Name == "mizan.outbox.waiting"));

        Find(MetricPattern()).Except(reported.SelectMany(PrometheusNames)).ShouldBeEmpty();
        Find(LabelPattern()).Except(reported.SelectMany(Labels)).Except(OtherLabels).ShouldBeEmpty();
        Find(UseCasePattern()).Except(reported.SelectMany(metric => ValuesOf(metric, "mizan.use_case"))).ShouldBeEmpty();
        Find(PoolPattern()).Except(reported.SelectMany(metric => ValuesOf(metric, "db.client.connection.pool.name"))).ShouldBeEmpty();
    }

    private static HashSet<string> Find(Regex pattern)
    {
        var found = pattern.Matches(Questions).SelectMany(match => match.Groups["name"].Captures).ToList();
        found.ShouldNotBeEmpty();
        return [.. found.Select(capture => capture.Value)];
    }

    /// <summary>Prometheus adds the unit and the kind of a measurement to its name.</summary>
    private static IEnumerable<string> PrometheusNames(Metric metric)
    {
        var name = metric.Name.Replace('.', '_') + (metric.Unit == "s" ? "_seconds" : string.Empty);
        return metric.MetricType switch
        {
            MetricType.Histogram => [$"{name}_bucket", $"{name}_count", $"{name}_sum"],
            MetricType.LongSum or MetricType.DoubleSum => [$"{name}_total"],
            _ => [name],
        };
    }

    private static IEnumerable<string> Labels(Metric metric) => Tags(metric).Select(tag => tag.Key.Replace('.', '_'));

    private static IEnumerable<string> ValuesOf(Metric metric, string label) =>
        Tags(metric).Where(tag => tag.Key == label).Select(tag => (string)tag.Value!);

    private static List<KeyValuePair<string, object?>> Tags(Metric metric)
    {
        var tags = new List<KeyValuePair<string, object?>>();
        foreach (ref readonly var point in metric.GetMetricPoints())
        {
            foreach (var tag in point.Tags)
            {
                tags.Add(tag);
            }
        }

        return tags;
    }

    [GeneratedRegex(@"(?<!by \([^)]*)\b(?<name>(?:mizan|db|dotnet|http|aspnetcore)_\w+)(?=\{|\[|\))")]
    private static partial Regex MetricPattern();

    /// <summary>What a query filters by, groups by or shows: {name="value"}, by (name, name) and {{name}}.</summary>
    [GeneratedRegex(@"[{,]\s*(?<name>\w+)=~?\\?""|by \((?:(?<name>\w+)(?:, )?)+\)|\{\{(?<name>\w+)\}\}")]
    private static partial Regex LabelPattern();

    [GeneratedRegex(@"mizan_use_case=\\?""(?<name>\w+)")]
    private static partial Regex UseCasePattern();

    [GeneratedRegex(@"db_client_connection_pool_name=\\?""(?<name>\w+)")]
    private static partial Regex PoolPattern();

    /// <summary>Collects exactly what the real configuration would send away.</summary>
    public sealed class MonitoredApi(PostgresServer server) : LedgerApi(server)
    {
        private readonly List<Metric> _metrics = [];

        public IReadOnlyList<Metric> Report()
        {
            _metrics.Clear();
            Services.GetRequiredService<MeterProvider>().ForceFlush();
            return _metrics;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "http://localhost:1");
            builder.ConfigureTestServices(services => services
                .ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddInMemoryExporter(_metrics)));
        }
    }
}
