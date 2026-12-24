using System.Collections.Concurrent;
using System.Reflection;

namespace Mizan.Database;

/// <summary>The .sql files of a project. They are in a folder "Sql" and embedded into its assembly.</summary>
/// <param name="neighbour">A class that is next to that folder.</param>
public sealed class SqlFolder(Type neighbour)
{
    private static readonly ConcurrentDictionary<string, string> NamesByStatement = new();

    private readonly Assembly _assembly = neighbour.Assembly;
    private readonly string _prefix = $"{neighbour.Namespace}.Sql.";

    /// <summary>The names of all files, in the way that <see cref="Read"/> understands them.</summary>
    public IEnumerable<string> Names => _assembly.GetManifestResourceNames()
        .Where(resource => resource.StartsWith(_prefix, StringComparison.Ordinal))
        .Select(resource => resource[_prefix.Length..^".sql".Length]);

    /// <param name="name">The path of the file, with points and without its ending: "Users.Insert".</param>
    public string Read(string name)
    {
        using var stream = _assembly.GetManifestResourceStream($"{_prefix}{name}.sql")
            ?? throw new InvalidOperationException($"{neighbour.Namespace} has no SQL file named '{name}'.");
        using var reader = new StreamReader(stream);
        var statement = reader.ReadToEnd();

        NamesByStatement[statement] = name;
        return statement;
    }

    /// <summary>The name of the file that a statement comes from. In a trace it says more than the statement.</summary>
    public static string? NameOf(string statement) => NamesByStatement.GetValueOrDefault(statement);
}
