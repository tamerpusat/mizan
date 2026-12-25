using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.Loader;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace Mizan.ArchitectureTests;

/// <summary>Everything that the solution consists of.</summary>
internal static class Assemblies
{
    public static readonly Assembly[] BuildingBlocks =
        [.. Load("SharedKernel", "UseCases", "Workers", "Database", "Messaging", "Hosting")];

    /// <summary>What can be deployed on its own, each with the assemblies that belong to it alone.</summary>
    public static readonly Assembly[][] Applications =
    [
        [.. Load("Gateway")],
        [.. Load("Ledger.Domain", "Ledger.Application", "Ledger.Persistence", "Ledger.Infrastructure", "Ledger.Api")],
        [.. Load("Notifications")],
        [.. Load("Risk")],
        [.. Load("Banking")],
    ];

    public static readonly Assembly[] All = [.. BuildingBlocks, .. Applications.SelectMany(assemblies => assemblies)];

    private static readonly Architecture Architecture = new ArchLoader().LoadAssemblies(All).Build();

    /// <param name="name">What follows after "Mizan.".</param>
    public static Assembly Named(string name) => All.Single(assembly => assembly.GetName().Name == $"Mizan.{name}");

    /// <summary>What follows after "Mizan." in the names of all its assemblies, such as "Ledger".</summary>
    public static string NameOf(Assembly[] application) => application[0].GetName().Name!.Split('.')[1];

    /// <summary>What the compiled assembly really uses, whether it is a project, a package or a framework.</summary>
    public static IEnumerable<string> ReferencesOf(Assembly assembly) => assembly.GetReferencedAssemblies()
        .Select(reference => reference.Name!)
        .Where(name => !name.StartsWith("System.", StringComparison.Ordinal));

    public static GivenTypesConjunction TypesIn(params Assembly[] assemblies) =>
        Types().That().ResideInAssembly(assemblies[0], assemblies[1..]);

    public static void Check(TypesShouldConjunction rule)
    {
        var violations = rule.Evaluate(Architecture)
            .Where(result => !result.Passed)
            .Select(result => result.Description);

        violations.ShouldBeEmpty();
    }

    /// <summary>
    /// Everything that these types use, whoever has made it. The conditions of the library, such as OnlyDependOn, would
    /// leave out what does not belong to the solution.
    /// </summary>
    public static IEnumerable<ITypeDependency> DependenciesOf(GivenTypesConjunction types)
    {
        var found = types.GetObjects(Architecture).ToList();
        found.ShouldNotBeEmpty();
        return found.SelectMany(type => type.Dependencies);
    }

    private static IEnumerable<Assembly> Load(params string[] names) =>
        names.Select(name => Assembly.Load($"Mizan.{name}"));
}
