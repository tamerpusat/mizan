using System.Collections.Concurrent;

namespace Mizan.Persistence;

/// <summary>Reads the .sql files that are embedded in this assembly.</summary>
internal static class SqlFile
{
    public const string ResourcePrefix = "Mizan.Persistence.Sql.";

    private static readonly ConcurrentDictionary<string, string> NamesByStatement = new();

    public static string Read(string name)
    {
        using var stream = typeof(SqlFile).Assembly.GetManifestResourceStream($"{ResourcePrefix}{name}.sql")
            ?? throw new InvalidOperationException($"There is no embedded SQL file named '{name}'.");
        using var reader = new StreamReader(stream);
        var statement = reader.ReadToEnd();

        NamesByStatement[statement] = name;
        return statement;
    }

    /// <summary>The name of the file that a statement comes from. In a trace it says more than the statement.</summary>
    public static string? NameOf(string statement) => NamesByStatement.GetValueOrDefault(statement);
}
