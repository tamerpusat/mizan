using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static Mizan.ArchitectureTests.Assemblies;

namespace Mizan.ArchitectureTests;

/// <summary>What keeps several services from growing into one that is merely spread over several processes.</summary>
public sealed class ServiceTests
{
    [Fact]
    public void Shared_kernel_depends_on_nothing_but_dotnet() =>
        ReferencesOf(Named("SharedKernel")).ShouldBeEmpty();

    /// <summary>They talk to each other in messages. A shared class would force them to be deployed together.</summary>
    [Fact]
    public void No_service_uses_the_code_of_another()
    {
        var allowed = BuildingBlocks.Select(assembly => assembly.GetName().Name!).ToList();

        foreach (var application in Applications)
        {
            var own = application.Select(assembly => assembly.GetName().Name!);
            application.SelectMany(ReferencesOf)
                .Where(name => name.StartsWith("Mizan.", StringComparison.Ordinal))
                .Except([.. allowed, .. own])
                .ShouldBeEmpty();
        }
    }

    [Fact]
    public void What_all_services_share_knows_none_of_them() =>
        BuildingBlocks.SelectMany(ReferencesOf)
            .Where(name => name.StartsWith("Mizan.", StringComparison.Ordinal))
            .Except(BuildingBlocks.Select(assembly => assembly.GetName().Name!))
            .ShouldBeEmpty();

    /// <summary>It only passes requests on. As soon as it knows a rule or a database, it is a service itself.</summary>
    [Fact]
    public void The_gateway_has_no_business_logic_and_no_database() =>
        ReferencesOf(Named("Gateway"))
            .Where(name => name.StartsWith("Mizan.", StringComparison.Ordinal))
            .ShouldBe(["Mizan.Hosting"]);

    [Fact]
    public void Only_the_data_access_layers_talk_to_the_database() =>
        Check(TypesIn([.. All.Except([Named("Database"), Named("Ledger.Persistence")])]).Should().NotDependOnAny(
            Types(true).That().ResideInNamespaceMatching(@"^(Dapper|Npgsql|DbUp|System\.Data)")));

    [Fact]
    public void Dapper_is_called_in_one_place_so_the_transaction_cannot_be_forgotten() =>
        Check(TypesIn(All)
            .And().DoNotHaveNameMatching("^(DbSession|DatabaseMigrator|DapperConfiguration|DateTimeOffsetHandler)$")
            .Should().NotDependOnAny(Types(true).That().ResideInNamespaceMatching("^Dapper")));
}
