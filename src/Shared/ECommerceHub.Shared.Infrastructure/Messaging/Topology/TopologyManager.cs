using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Topology;

/// <summary>
/// Interface for managing RabbitMQ topology
/// </summary>
public interface ITopologyManager
{
    /// <summary>
    /// Initializes the complete topology (exchanges, queues, bindings)
    /// </summary>
    Task InitializeTopologyAsync(TopologyConfiguration configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Declares a single exchange
    /// </summary>
    Task DeclareExchangeAsync(ExchangeConfiguration exchangeConfig, CancellationToken cancellationToken = default);

    /// <summary>
    /// Declares a single queue
    /// </summary>
    Task DeclareQueueAsync(QueueConfiguration queueConfig, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a single binding
    /// </summary>
    Task CreateBindingAsync(BindingConfiguration bindingConfig, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies that topology exists and is configured correctly
    /// </summary>
    Task<bool> VerifyTopologyAsync(TopologyConfiguration configuration, CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages RabbitMQ topology creation and maintenance
/// </summary>
public class TopologyManager : ITopologyManager
{
    private readonly IConnection _connection;
    private readonly ILogger<TopologyManager> _logger;

    public TopologyManager(IConnection connection, ILogger<TopologyManager> logger)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Initializes the complete topology (exchanges, queues, bindings)
    /// </summary>
    public async Task InitializeTopologyAsync(TopologyConfiguration configuration, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Initializing RabbitMQ topology with {ExchangeCount} exchanges, {QueueCount} queues, and {BindingCount} bindings",
            configuration.Exchanges.Count, configuration.Queues.Count, configuration.Bindings.Count);

        using var channel = _connection.CreateModel();

        try
        {
            // Declare exchanges first
            foreach (var exchange in configuration.Exchanges)
            {
                await DeclareExchangeAsync(exchange, channel, cancellationToken);
            }

            // Declare queues
            foreach (var queue in configuration.Queues)
            {
                await DeclareQueueAsync(queue, channel, cancellationToken);
            }

            // Create bindings
            foreach (var binding in configuration.Bindings)
            {
                await CreateBindingAsync(binding, channel, cancellationToken);
            }

            _logger.LogInformation("Successfully initialized RabbitMQ topology");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize RabbitMQ topology");
            throw;
        }
    }

    /// <summary>
    /// Declares a single exchange
    /// </summary>
    public async Task DeclareExchangeAsync(ExchangeConfiguration exchangeConfig, CancellationToken cancellationToken = default)
    {
        using var channel = _connection.CreateModel();
        await DeclareExchangeAsync(exchangeConfig, channel, cancellationToken);
    }

    /// <summary>
    /// Declares a single queue
    /// </summary>
    public async Task DeclareQueueAsync(QueueConfiguration queueConfig, CancellationToken cancellationToken = default)
    {
        using var channel = _connection.CreateModel();
        await DeclareQueueAsync(queueConfig, channel, cancellationToken);
    }

    /// <summary>
    /// Creates a single binding
    /// </summary>
    public async Task CreateBindingAsync(BindingConfiguration bindingConfig, CancellationToken cancellationToken = default)
    {
        using var channel = _connection.CreateModel();
        await CreateBindingAsync(bindingConfig, channel, cancellationToken);
    }

    /// <summary>
    /// Verifies that topology exists and is configured correctly
    /// </summary>
    public async Task<bool> VerifyTopologyAsync(TopologyConfiguration configuration, CancellationToken cancellationToken = default)
    {
        try
        {
            using var channel = _connection.CreateModel();

            // Verify exchanges exist (passive declare)
            foreach (var exchange in configuration.Exchanges)
            {
                try
                {
                    channel.ExchangeDeclarePassive(exchange.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Exchange {ExchangeName} verification failed: {Error}", exchange.Name, ex.Message);
                    return false;
                }
            }

            // Verify queues exist (passive declare)
            foreach (var queue in configuration.Queues)
            {
                try
                {
                    channel.QueueDeclarePassive(queue.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Queue {QueueName} verification failed: {Error}", queue.Name, ex.Message);
                    return false;
                }
            }

            _logger.LogInformation("Topology verification completed successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Topology verification failed");
            return false;
        }
    }

    private async Task DeclareExchangeAsync(ExchangeConfiguration exchangeConfig, IModel channel, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Declaring exchange {ExchangeName} of type {ExchangeType}", exchangeConfig.Name, exchangeConfig.Type);

        channel.ExchangeDeclare(
            exchange: exchangeConfig.Name,
            type: exchangeConfig.Type,
            durable: exchangeConfig.Durable,
            autoDelete: exchangeConfig.AutoDelete,
            arguments: exchangeConfig.Arguments);

        await Task.CompletedTask;
    }

    private async Task DeclareQueueAsync(QueueConfiguration queueConfig, IModel channel, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Declaring queue {QueueName}", queueConfig.Name);

        // Build queue arguments
        var arguments = new Dictionary<string, object>(queueConfig.Arguments ?? new Dictionary<string, object>());

        // Add dead letter exchange if specified
        if (!string.IsNullOrEmpty(queueConfig.DeadLetterExchange))
        {
            arguments["x-dead-letter-exchange"] = queueConfig.DeadLetterExchange;
            
            if (!string.IsNullOrEmpty(queueConfig.DeadLetterRoutingKey))
            {
                arguments["x-dead-letter-routing-key"] = queueConfig.DeadLetterRoutingKey;
            }
        }

        // Add message TTL if specified
        if (queueConfig.MessageTtlMilliseconds.HasValue)
        {
            arguments["x-message-ttl"] = queueConfig.MessageTtlMilliseconds.Value;
        }

        // Add max priority if specified
        if (queueConfig.MaxPriority.HasValue)
        {
            arguments["x-max-priority"] = queueConfig.MaxPriority.Value;
        }

        // Add max length if specified
        if (queueConfig.MaxLength.HasValue)
        {
            arguments["x-max-length"] = queueConfig.MaxLength.Value;
        }

        channel.QueueDeclare(
            queue: queueConfig.Name,
            durable: queueConfig.Durable,
            exclusive: queueConfig.Exclusive,
            autoDelete: queueConfig.AutoDelete,
            arguments: arguments);

        await Task.CompletedTask;
    }

    private async Task CreateBindingAsync(BindingConfiguration bindingConfig, IModel channel, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Creating binding from queue {QueueName} to exchange {ExchangeName} with routing key {RoutingKey}",
            bindingConfig.QueueName, bindingConfig.ExchangeName, bindingConfig.RoutingKey);

        channel.QueueBind(
            queue: bindingConfig.QueueName,
            exchange: bindingConfig.ExchangeName,
            routingKey: bindingConfig.RoutingKey,
            arguments: bindingConfig.Arguments);

        await Task.CompletedTask;
    }
}