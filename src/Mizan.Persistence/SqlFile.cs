namespace Mizan.Persistence;

/// <summary>Reads the .sql files that are embedded in this assembly.</summary>
internal static class SqlFile
{
    public const string ResourcePrefix = "Mizan.Persistence.Sql.";

    public static string Read(string name)
    {
        using var stream = typeof(SqlFile).Assembly.GetManifestResourceStream($"{ResourcePrefix}{name}.sql")
            ?? throw new InvalidOperationException($"There is no embedded SQL file named '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
