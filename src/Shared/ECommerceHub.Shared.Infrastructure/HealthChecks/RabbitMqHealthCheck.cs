using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using ECommerceHub.Shared.Infrastructure.Messaging;

namespace ECommerceHub.Shared.Infrastructure.HealthChecks;

/// <summary>
/// Health check for RabbitMQ connectivity
/// </summary>
public class RabbitMqHealthCheck : IHealthCheck
{
    private readonly RabbitMqConfiguration _configuration;
    private readonly ILogger<RabbitMqHealthCheck> _logger;

    public RabbitMqHealthCheck(IOptions<RabbitMqConfiguration> configuration, ILogger<RabbitMqHealthCheck> logger)
    {
        _configuration = configuration.Value ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Checking RabbitMQ health");

            var factory = new ConnectionFactory
            {
                HostName = _configuration.HostName,
                Port = _configuration.Port,
                UserName = _configuration.UserName,
                Password = _configuration.Password,
                VirtualHost = _configuration.VirtualHost,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(10), // Shorter timeout for health checks
                RequestedHeartbeat = TimeSpan.FromSeconds(10)
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            // Verify the connection is open and working
            if (!connection.IsOpen)
            {
                throw new InvalidOperationException("RabbitMQ connection is not open");
            }

            if (!channel.IsOpen)
            {
                throw new InvalidOperationException("RabbitMQ channel is not open");
            }

            _logger.LogDebug("RabbitMQ health check passed");

            var data = new Dictionary<string, object>
            {
                ["host"] = _configuration.HostName,
                ["port"] = _configuration.Port,
                ["virtualHost"] = _configuration.VirtualHost
            };

            return HealthCheckResult.Healthy("RabbitMQ is healthy", data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RabbitMQ health check failed");

            return HealthCheckResult.Unhealthy(
                $"RabbitMQ is unhealthy: {ex.Message}",
                ex,
                new Dictionary<string, object>
                {
                    ["host"] = _configuration.HostName,
                    ["port"] = _configuration.Port,
                    ["error"] = ex.Message
                });
        }
    }
}