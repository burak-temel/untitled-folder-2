using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.Shared.Infrastructure.HealthChecks;

/// <summary>
/// Health check for database connectivity
/// </summary>
public class DatabaseHealthCheck<TDbContext> : IHealthCheck where TDbContext : DbContext
{
    private readonly TDbContext _context;
    private readonly ILogger<DatabaseHealthCheck<TDbContext>> _logger;

    public DatabaseHealthCheck(TDbContext context, ILogger<DatabaseHealthCheck<TDbContext>> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Checking database health for {ContextType}", typeof(TDbContext).Name);

            // Try to connect to the database
            await _context.Database.CanConnectAsync(cancellationToken);

            // Optionally, you can run a simple query to verify database functionality
            // var count = await _context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);

            _logger.LogDebug("Database health check passed for {ContextType}", typeof(TDbContext).Name);

            return HealthCheckResult.Healthy($"Database {typeof(TDbContext).Name} is healthy");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed for {ContextType}", typeof(TDbContext).Name);

            return HealthCheckResult.Unhealthy(
                $"Database {typeof(TDbContext).Name} is unhealthy: {ex.Message}",
                ex);
        }
    }
}