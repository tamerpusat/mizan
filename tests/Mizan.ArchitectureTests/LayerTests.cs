using System.Text.RegularExpressions;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static Mizan.ArchitectureTests.Assemblies;

namespace Mizan.ArchitectureTests;

/// <summary>
/// The rules that make layers more than folder names. Breaking one breaks the build. They are the same for every
/// service, whether its layers are projects, as in the ledger, or folders of a single one.
/// </summary>
public sealed class LayerTests
{
    /// <summary>What comes with .NET, except for the ways to a database.</summary>
    private const string DotNet = @"System(?!\.Data)|Microsoft\.CodeAnalysis|Microsoft\.Extensions\.DependencyInjection";

    public static TheoryData<string> Services => ["Ledger", "Notifications", "Risk", "Banking"];

    [Theory]
    [MemberData(nameof(Services))]
    public void Domain_knows_nothing_but_the_shared_kernel(string service) =>
        ShouldOnlyUse(service, "Domain", $@"{DotNet}|Mizan\.SharedKernel|Mizan\.{service}\.Domain");

    [Theory]
    [MemberData(nameof(Services))]
    public void Application_does_not_know_how_data_is_stored_sent_or_served(string service) =>
        ShouldOnlyUse(
            service,
            "Application",
            $@"{DotNet}|MediatR|FluentValidation|Mizan\.(SharedKernel|UseCases)|Mizan\.{service}\.(Domain|Application)");

    [Theory]
    [MemberData(nameof(Services))]
    public void Persistence_does_not_know_who_uses_it(string service) =>
        ShouldNotUse(service, "Persistence", $@"Mizan\.{service}\.(Infrastructure|Api)");

    [Theory]
    [InlineData("Ledger")]
    [InlineData("Banking")]
    public void Infrastructure_does_not_reach_around_the_application(string service) =>
        ShouldNotUse(service, "Infrastructure", $@"Mizan\.{service}\.(Persistence|Api)");

    [Theory]
    [MemberData(nameof(Services))]
    public void Only_persistence_talks_to_the_database(string service) =>
        ShouldNotUse(service, "(?!Persistence)", @"Dapper|Npgsql|DbUp|System\.Data");

    private static void ShouldOnlyUse(string service, string layer, string allowed) =>
        ShouldNotUse(service, layer, $"(?!{allowed})");

    private static void ShouldNotUse(string service, string layer, string forbidden) =>
        DependenciesOf(Types().That().ResideInNamespaceMatching($@"^Mizan\.{service}\.{layer}"))
            .Where(dependency => Regex.IsMatch(dependency.Target.FullName, $"^({forbidden})"))
            .Select(dependency => $"{dependency.Origin.FullName} uses {dependency.Target.FullName}")
            .Distinct()
            .ShouldBeEmpty();
}
