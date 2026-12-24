using System.Text.RegularExpressions;

namespace Mizan.ArchitectureTests;

/// <summary>Whoever is woken up by an alert should not have to search for what to do.</summary>
public sealed partial class RunbookTests
{
    private static readonly string Alerts = Read("alerts.yaml");
    private static readonly string Runbook = Read("runbook.md");

    [Fact]
    public void Every_alert_has_a_chapter_and_leads_to_it()
    {
        var alerts = Find(AlertPattern(), Alerts);

        alerts.ShouldNotBeEmpty();
        Find(ChapterPattern(), Runbook).ShouldBe(alerts);
        Find(LinkPattern(), Alerts).ShouldBe(alerts.Select(alert => alert.ToLowerInvariant()));
    }

    /// <summary>A service that is gone cannot raise an alert itself. Somebody has to know that it should be there.</summary>
    [Fact]
    public void Every_service_is_missed_when_it_is_silent()
    {
        var names = Assemblies.Applications.Select(application => Assemblies.NameOf(application).ToLowerInvariant());

        Find(MissedServicePattern(), Alerts).ShouldBe(names, ignoreOrder: true);
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ops", file));

    private static List<string> Find(Regex pattern, string text) =>
        [.. pattern.Matches(text).Select(match => match.Groups[1].Value)];

    [GeneratedRegex(@"- alert: (\w+)")]
    private static partial Regex AlertPattern();

    [GeneratedRegex(@"^## (\w+)\r?$", RegexOptions.Multiline)]
    private static partial Regex ChapterPattern();

    [GeneratedRegex(@"absent_over_time\(\w+\{service_name=""(\w+)""\}")]
    private static partial Regex MissedServicePattern();

    [GeneratedRegex(@"runbook_url: \S+/docs/runbook\.md#(\w+)")]
    private static partial Regex LinkPattern();
}
