using IndiaWorks.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IndiaWorks.Api.Health;

internal sealed class DatabaseReadinessCheck(AppDbContext database) : IHealthCheck
{
    public const string Tag = "readiness";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var expected = database.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
            var applied = await database.Database.GetAppliedMigrationsAsync(cancellationToken);
            return expected.Count > 0 && expected.SetEquals(applied)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("SQL migration history differs from the application.");
        }
        catch (SqlException)
        {
            return HealthCheckResult.Unhealthy("SQL is unavailable.");
        }
    }
}
