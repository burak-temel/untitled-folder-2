using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Connection;
using ECommerceHub.Shared.Infrastructure.Messaging.Monitoring;
using ECommerceHub.Shared.Infrastructure.Messaging.Publishers;
using ECommerceHub.Shared.Infrastructure.Messaging.Resilience;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;

namespace ECommerceHub.Shared.Infrastructure.Extensions;

/// <summary>
/// Extension methods for configuring messaging services
/// </summary>
public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Adds enterprise RabbitMQ messaging services to the service collection
    /// </summary>
    public static IServiceCollection AddRabbitMqMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure settings
        var rabbitMqSection = configuration.GetSection(RabbitMqConfiguration.SectionName);
        services.Configure<RabbitMqConfiguration>(options => rabbitMqSection.Bind(options));
        // Use default configurations for sub-components
        services.Configure<ConnectionPoolConfiguration>(_ => { });
        services.Configure<RetryPolicyConfiguration>(_ => { });
        services.Configure<CircuitBreakerConfiguration>(_ => { });

        // Register core messaging services
        services.AddSingleton<IRabbitMqConnectionManager, RabbitMqConnectionManager>();
        services.AddSingleton<ITopologyManager>(provider =>
        {
            var connectionManager = provider.GetRequiredService<IRabbitMqConnectionManager>();
            var logger = provider.GetRequiredService<ILogger<TopologyManager>>();
            var connection = connectionManager.GetConnection();
            return new TopologyManager(connection, logger);
        });

        // Register resilience services
        services.AddSingleton<RetryPolicy>(provider =>
        {
            var config = provider.GetRequiredService<IOptions<RetryPolicyConfiguration>>().Value;
            var logger = provider.GetRequiredService<ILogger<RetryPolicy>>();
            return new RetryPolicy(config, logger);
        });

        services.AddSingleton<CircuitBreakerPolicy>(provider =>
        {
            var config = provider.GetRequiredService<IOptions<CircuitBreakerConfiguration>>().Value;
            var logger = provider.GetRequiredService<ILogger<CircuitBreakerPolicy>>();
            return new CircuitBreakerPolicy(config, logger);
        });

        // Register message bus
        services.AddSingleton<IMessageBus, EnterpriseRabbitMqMessageBus>();

        // Register publishers
        services.AddSingleton<IEventPublisher, EventPublisher>();
        services.AddSingleton<ICommandPublisher, CommandPublisher>();

        // Register monitoring services
        services.AddSingleton<ICorrelationIdGenerator, CorrelationIdGenerator>();
        services.AddSingleton<IMessageTracker, InMemoryMessageTracker>();

        return services;
    }

    /// <summary>
    /// Adds RabbitMQ messaging with custom configuration
    /// </summary>
    public static IServiceCollection AddRabbitMqMessaging(
        this IServiceCollection services, 
        Action<RabbitMqConfiguration> configureRabbitMq,
        Action<ConnectionPoolConfiguration>? configureConnectionPool = null,
        Action<RetryPolicyConfiguration>? configureRetryPolicy = null,
        Action<CircuitBreakerConfiguration>? configureCircuitBreaker = null)
    {
        // Configure settings with delegates
        services.Configure(configureRabbitMq);
        
        if (configureConnectionPool != null)
        {
            services.Configure(configureConnectionPool);
        }
        else
        {
            services.Configure<ConnectionPoolConfiguration>(_ => { }); // Default configuration
        }

        if (configureRetryPolicy != null)
        {
            services.Configure(configureRetryPolicy);
        }
        else
        {
            services.Configure<RetryPolicyConfiguration>(_ => { }); // Default configuration
        }

        if (configureCircuitBreaker != null)
        {
            services.Configure(configureCircuitBreaker);
        }
        else
        {
            services.Configure<CircuitBreakerConfiguration>(_ => { }); // Default configuration
        }

        return AddRabbitMqServicesInternal(services);
    }

    /// <summary>
    /// Initializes RabbitMQ topology on application startup
    /// </summary>
    public static async Task InitializeRabbitMqTopologyAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var topologyManager = scope.ServiceProvider.GetRequiredService<ITopologyManager>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<TopologyManager>>();

        try
        {
            var topology = ECommerceTopology.GetConfiguration();
            await topologyManager.InitializeTopologyAsync(topology);
            
            logger.LogInformation("Successfully initialized RabbitMQ topology");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to initialize RabbitMQ topology");
            throw;
        }
    }

    /// <summary>
    /// Adds health checks for RabbitMQ
    /// </summary>
    public static IServiceCollection AddRabbitMqHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<HealthChecks.RabbitMqHealthCheck>("rabbitmq", tags: new[] { "messaging", "rabbitmq" });

        return services;
    }

    private static IServiceCollection AddRabbitMqServicesInternal(IServiceCollection services)
    {
        // Register core messaging services
        services.AddSingleton<IRabbitMqConnectionManager, RabbitMqConnectionManager>();
        services.AddSingleton<ITopologyManager>(provider =>
        {
            var connectionManager = provider.GetRequiredService<IRabbitMqConnectionManager>();
            var logger = provider.GetRequiredService<ILogger<TopologyManager>>();
            var connection = connectionManager.GetConnection();
            return new TopologyManager(connection, logger);
        });

        // Register resilience services
        services.AddSingleton<RetryPolicy>(provider =>
        {
            var config = provider.GetRequiredService<IOptions<RetryPolicyConfiguration>>().Value;
            var logger = provider.GetRequiredService<ILogger<RetryPolicy>>();
            return new RetryPolicy(config, logger);
        });

        services.AddSingleton<CircuitBreakerPolicy>(provider =>
        {
            var config = provider.GetRequiredService<IOptions<CircuitBreakerConfiguration>>().Value;
            var logger = provider.GetRequiredService<ILogger<CircuitBreakerPolicy>>();
            return new CircuitBreakerPolicy(config, logger);
        });

        // Register message bus
        services.AddSingleton<IMessageBus, EnterpriseRabbitMqMessageBus>();

        // Register publishers
        services.AddSingleton<IEventPublisher, EventPublisher>();
        services.AddSingleton<ICommandPublisher, CommandPublisher>();

        // Register monitoring services
        services.AddSingleton<ICorrelationIdGenerator, CorrelationIdGenerator>();
        services.AddSingleton<IMessageTracker, InMemoryMessageTracker>();

        return services;
    }
}

/// <summary>
/// Default configuration values for RabbitMQ messaging
/// </summary>
public static class MessagingDefaults
{
    /// <summary>
    /// Gets default RabbitMQ configuration
    /// </summary>
    public static RabbitMqConfiguration GetDefaultRabbitMqConfiguration()
    {
        return new RabbitMqConfiguration
        {
            HostName = "localhost",
            Port = 5672,
            UserName = "guest",
            Password = "guest",
            VirtualHost = "/",
            MaxRetryAttempts = 3,
            RetryDelayMilliseconds = 1000,
            ConnectionTimeoutSeconds = 30,
            HeartbeatIntervalSeconds = 60,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryIntervalSeconds = 5,
            DefaultRequestTimeoutSeconds = 30
        };
    }

    /// <summary>
    /// Gets default connection pool configuration
    /// </summary>
    public static ConnectionPoolConfiguration GetDefaultConnectionPoolConfiguration()
    {
        return new ConnectionPoolConfiguration
        {
            MaxConnections = 10,
            MaxChannelsPerConnection = 20,
            ConnectionIdleTimeoutMinutes = 30,
            ChannelIdleTimeoutMinutes = 15,
            HealthCheckIntervalSeconds = 30
        };
    }

    /// <summary>
    /// Gets default retry policy configuration
    /// </summary>
    public static RetryPolicyConfiguration GetDefaultRetryPolicyConfiguration()
    {
        return new RetryPolicyConfiguration
        {
            MaxRetryAttempts = 3,
            InitialDelayMilliseconds = 1000,
            MaxDelayMilliseconds = 30000,
            BackoffMultiplier = 2.0,
            JitterFactor = 0.1,
            UseExponentialBackoff = true
        };
    }

    /// <summary>
    /// Gets default circuit breaker configuration
    /// </summary>
    public static CircuitBreakerConfiguration GetDefaultCircuitBreakerConfiguration()
    {
        return new CircuitBreakerConfiguration
        {
            FailureThreshold = 5,
            RecoveryTimeoutMilliseconds = 30000,
            SuccessThreshold = 3,
            TimeWindowMilliseconds = 60000
        };
    }
}