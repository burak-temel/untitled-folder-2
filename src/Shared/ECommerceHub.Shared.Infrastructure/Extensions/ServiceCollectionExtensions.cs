using ECommerceHub.Shared.Infrastructure.HealthChecks;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Connection;
using ECommerceHub.Shared.Infrastructure.Messaging.Publishers;
using ECommerceHub.Shared.Infrastructure.Messaging.Services;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

namespace ECommerceHub.Shared.Infrastructure.Extensions;

/// <summary>
/// Extension methods for configuring shared infrastructure services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds PostgreSQL database context with health checks
    /// </summary>
    public static IServiceCollection AddPostgreSqlDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection")
        where TContext : DbContext
    {
        var connectionString = configuration.GetConnectionString(connectionStringName);
        
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Connection string '{connectionStringName}' not found in configuration");
        }

        services.AddDbContext<TContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
            });

            // Enable sensitive data logging in development
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Add database health check
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck<TContext>>(
                $"database-{typeof(TContext).Name.ToLowerInvariant()}",
                HealthStatus.Unhealthy,
                new[] { "database", "postgresql" });

        return services;
    }

    /// <summary>
    /// Adds repository pattern services
    /// </summary>
    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        return services;
    }

    /// <summary>
    /// Adds RabbitMQ message bus with health checks
    /// </summary>
    public static IServiceCollection AddRabbitMqMessageBus(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<RabbitMqConfiguration>(options =>
        {
            var section = configuration.GetSection(RabbitMqConfiguration.SectionName);
            options.HostName = section["HostName"] ?? "localhost";
            options.Port = int.Parse(section["Port"] ?? "5672");
            options.UserName = section["UserName"] ?? "guest";
            options.Password = section["Password"] ?? "guest";
            options.VirtualHost = section["VirtualHost"] ?? "/";
        });

        services.AddSingleton<IMessageBus, SimpleRabbitMqMessageBus>();

        // Add RabbitMQ health check
        services.AddHealthChecks()
            .AddCheck<RabbitMqHealthCheck>(
                "rabbitmq",
                HealthStatus.Unhealthy,
                new[] { "messaging", "rabbitmq" });

        return services;
    }

    /// <summary>
    /// Adds complete RabbitMQ messaging infrastructure with consumer support
    /// </summary>
    public static IServiceCollection AddRabbitMqMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add RabbitMQ configuration
        services.Configure<RabbitMqConfiguration>(options =>
        {
            var section = configuration.GetSection(RabbitMqConfiguration.SectionName);
            options.HostName = section["HostName"] ?? "localhost";
            options.Port = int.Parse(section["Port"] ?? "5672");
            options.UserName = section["UserName"] ?? "guest";
            options.Password = section["Password"] ?? "guest";
            options.VirtualHost = section["VirtualHost"] ?? "/";
        });

        // Add core messaging services
        services.AddSingleton<IRabbitMqConnectionManager, RabbitMqConnectionManager>();
        services.AddSingleton<ITopologyManager, TopologyManager>();
        services.AddSingleton<IMessageBus, SimpleRabbitMqMessageBus>();
        services.AddSingleton<IEventPublisher, EventPublisher>();

        // Add RabbitMQ health check
        services.AddHealthChecks()
            .AddCheck<RabbitMqHealthCheck>(
                "rabbitmq",
                HealthStatus.Unhealthy,
                new[] { "messaging", "rabbitmq" });

        return services;
    }

    /// <summary>
    /// Adds basic health checks
    /// </summary>
    public static IServiceCollection AddBasicHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy("Service is running"));

        return services;
    }

    private static string GetApplicationName()
    {
        return System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "Unknown";
    }
}