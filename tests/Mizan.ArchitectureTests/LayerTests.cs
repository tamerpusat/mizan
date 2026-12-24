using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static Mizan.ArchitectureTests.Assemblies;
using Assembly = System.Reflection.Assembly;

namespace Mizan.ArchitectureTests;

/// <summary>The rules that make the layers of the ledger more than folder names. Breaking one breaks the build.</summary>
public sealed class LayerTests
{
    private static readonly Assembly Domain = Named("Ledger.Domain");
    private static readonly Assembly Application = Named("Ledger.Application");
    private static readonly Assembly Persistence = Named("Ledger.Persistence");
    private static readonly Assembly Infrastructure = Named("Ledger.Infrastructure");
    private static readonly Assembly Api = Named("Ledger.Api");

    [Fact]
    public void Domain_depends_on_nothing_but_the_shared_kernel() =>
        ReferencesOf(Domain).ShouldBe(["Mizan.SharedKernel"]);

    [Fact]
    public void Application_does_not_know_how_data_is_stored_or_served() =>
        Check(TypesIn(Application).Should().NotDependOnAny(
            Types(true).That().ResideInAssembly(Persistence, Infrastructure, Api, Named("Database"), Named("Hosting"))
                .Or().ResideInNamespaceMatching(@"^(Dapper|Npgsql|DbUp|System\.Data|Microsoft\.AspNetCore)")));

    [Fact]
    public void Persistence_and_infrastructure_do_not_know_each_other()
    {
        Check(TypesIn(Persistence).Should().NotDependOnAny(Types(true).That().ResideInAssembly(Infrastructure, Api)));
        Check(TypesIn(Infrastructure).Should().NotDependOnAny(Types(true).That().ResideInAssembly(Persistence, Api)));
    }
}
