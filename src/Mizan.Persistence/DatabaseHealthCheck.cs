using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Mizan.Persistence;

/// <summary>Tells whether the application can reach its database and may receive traffic.</summary>
internal sealed class DatabaseHealthCheck(DbSession session) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await session.QueryAsync<int>(Sql.Health.Ping, parameters: null, cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (NpgsqlException exception)
        {
            return HealthCheckResult.Unhealthy("The database cannot be reached.", exception);
        }
    }
}
