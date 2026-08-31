using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using WedInvite.Web.Data;

namespace WedInvite.Web.Infrastructure;

public sealed class DatabaseHealthCheck(WeddingDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Cannot connect to the wedding database.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Wedding database check failed.", ex);
        }
    }
}
