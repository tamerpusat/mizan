using ArchUnitNET.Domain;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.Loader;
using Mizan.Domain.Wallets;
using Mizan.Persistence;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace Mizan.ArchitectureTests;

/// <summary>The rules that make the layers more than folder names. Breaking one breaks the build.</summary>
public sealed class LayerTests
{
    private static readonly Assembly SharedKernel = typeof(Result).Assembly;
    private static readonly Assembly Domain = typeof(Wallet).Assembly;
    private static readonly Assembly Application = typeof(Mizan.Application.DependencyInjection).Assembly;
    private static readonly Assembly Persistence = typeof(DatabaseMigrator).Assembly;
    private static readonly Assembly Infrastructure = typeof(Mizan.Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(SharedKernel, Domain, Application, Persistence, Infrastructure, Api)
        .Build();

    [Fact]
    public void Shared_kernel_depends_on_nothing_but_dotnet() =>
        ReferencesOf(SharedKernel).ShouldBeEmpty();

    [Fact]
    public void Domain_depends_on_nothing_but_the_shared_kernel() =>
        ReferencesOf(Domain).ShouldBe([SharedKernel.GetName().Name]);

    [Fact]
    public void Application_does_not_know_how_data_is_stored_or_served() =>
        Check(TypesIn(Application).Should().NotDependOnAny(
            Types(true).That().ResideInAssembly(Persistence)
                .Or().ResideInAssembly(Infrastructure)
                .Or().ResideInAssembly(Api)
                .Or().ResideInNamespaceMatching(@"^(Dapper|Npgsql|DbUp|System\.Data|Microsoft\.AspNetCore)")));

    [Fact]
    public void Only_the_data_access_layer_talks_to_the_database() =>
        Check(Types().That().DoNotResideInAssembly(Persistence).Should().NotDependOnAny(
            Types(true).That().ResideInNamespaceMatching(@"^(Dapper|Npgsql|DbUp|System\.Data)")));

    [Fact]
    public void Dapper_is_called_in_one_place_so_the_transaction_cannot_be_forgotten() =>
        Check(TypesIn(Persistence)
            .And().DoNotHaveNameMatching("^(DbSession|DatabaseMigrator|DapperConfiguration|DateTimeOffsetHandler)$")
            .Should().NotDependOnAny(Types(true).That().ResideInNamespaceMatching("^Dapper")));

    [Fact]
    public void Persistence_and_infrastructure_do_not_know_each_other()
    {
        Check(TypesIn(Persistence).Should().NotDependOnAny(
            Types(true).That().ResideInAssembly(Infrastructure).Or().ResideInAssembly(Api)));
        Check(TypesIn(Infrastructure).Should().NotDependOnAny(
            Types(true).That().ResideInAssembly(Persistence).Or().ResideInAssembly(Api)));
    }

    /// <summary>What the compiled assembly really uses, whether it is a project, a package or a framework.</summary>
    private static IEnumerable<string?> ReferencesOf(Assembly assembly) => assembly.GetReferencedAssemblies()
        .Select(reference => reference.Name)
        .Where(name => !name!.StartsWith("System.", StringComparison.Ordinal));

    private static GivenTypesConjunction TypesIn(Assembly assembly) =>
        Types().That().ResideInAssembly(assembly);

    private static void Check(TypesShouldConjunction rule)
    {
        var violations = rule.Evaluate(Architecture)
            .Where(result => !result.Passed)
            .Select(result => result.Description);

        violations.ShouldBeEmpty();
    }
}
