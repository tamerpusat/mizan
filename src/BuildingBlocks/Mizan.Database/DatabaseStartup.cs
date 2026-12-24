using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Mizan.Database;

public static class DatabaseStartup
{
    public static string GetDatabaseConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("Database")
        ?? throw new InvalidOperationException("Set the connection string 'ConnectionStrings:Database'.");

    /// <summary>Does nothing unless the configuration asks for it. In production, a deployment may want to do it itself.</summary>
    public static async Task MigrateDatabaseAsync(this IHost host)
    {
        if (host.Services.GetRequiredService<IConfiguration>().GetValue<bool>("Database:MigrateOnStartup"))
        {
            await host.Services.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None);
        }
    }
}
