using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ECommerceHub.Shared.Infrastructure.Messaging.Connection;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Services;

/// <summary>
/// Background service that consumes messages from RabbitMQ and dispatches them to appropriate handlers
/// </summary>
public class MessageConsumerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MessageConsumerService> _logger;
    private readonly IRabbitMqConnectionManager _connectionManager;
    private readonly string _queueName;
    private readonly Dictionary<string, Type> _eventTypeMapping;
    private IModel? _channel;
    private string? _consumerTag;

    public MessageConsumerService(
        IServiceProvider serviceProvider,
        ILogger<MessageConsumerService> logger,
        IRabbitMqConnectionManager connectionManager,
        string queueName,
        Dictionary<string, Type> eventTypeMapping)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        _queueName = queueName ?? throw new ArgumentNullException(nameof(queueName));
        _eventTypeMapping = eventTypeMapping ?? throw new ArgumentNullException(nameof(eventTypeMapping));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting MessageConsumerService for queue: {QueueName}", _queueName);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await StartConsumingAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MessageConsumerService for queue {QueueName}. Retrying in 5 seconds...", _queueName);
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task StartConsumingAsync(CancellationToken stoppingToken)
    {
        var connection = _connectionManager.GetConnection();
        _channel = connection.CreateModel();

        // Configure channel
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

        // Create consumer
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (sender, ea) =>
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var routingKey = ea.RoutingKey;
            
            try
            {
                _logger.LogDebug("Received message with routing key: {RoutingKey} on queue: {QueueName}", routingKey, _queueName);

                // Get message body
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);

                // Extract correlation ID
                var correlationId = ea.BasicProperties?.CorrelationId ?? Guid.NewGuid().ToString();

                // Find handler type based on routing key
                if (!_eventTypeMapping.TryGetValue(routingKey, out var eventType))
                {
                    _logger.LogWarning("No handler found for routing key: {RoutingKey}", routingKey);
                    _channel.BasicNack(ea.DeliveryTag, false, false);
                    return;
                }

                // Deserialize message
                var eventMessage = JsonSerializer.Deserialize(message, eventType, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (eventMessage == null)
                {
                    _logger.LogError("Failed to deserialize message for routing key: {RoutingKey}", routingKey);
                    _channel.BasicNack(ea.DeliveryTag, false, false);
                    return;
                }

                // Create message context
                var context = new MessageContext
                {
                    CorrelationId = correlationId,
                    RoutingKey = routingKey,
                    Exchange = ea.Exchange,
                    ReceivedAt = DateTime.UtcNow,
                    Headers = ea.BasicProperties?.Headers?.ToDictionary(
                        kvp => kvp.Key, 
                        kvp => (object)(kvp.Value?.ToString() ?? string.Empty)) ?? new Dictionary<string, object>(),
                    ReplyTo = ea.BasicProperties?.ReplyTo,
                    DeliveryTag = ea.DeliveryTag
                };

                // Process message with handler
                using (var scope = _serviceProvider.CreateScope())
                {
                    // Find handler interface type
                    var handlerInterfaceType = typeof(IMessageHandler<>).MakeGenericType(eventType);
                    var handler = scope.ServiceProvider.GetService(handlerInterfaceType);

                    if (handler == null)
                    {
                        _logger.LogError("No handler registered for type: {EventType}", eventType.Name);
                        _channel.BasicNack(ea.DeliveryTag, false, false);
                        return;
                    }

                    // Invoke handler
                    var handleMethod = handlerInterfaceType.GetMethod("HandleAsync");
                    if (handleMethod == null)
                    {
                        _logger.LogError("HandleAsync method not found on handler for type: {EventType}", eventType.Name);
                        _channel.BasicNack(ea.DeliveryTag, false, false);
                        return;
                    }

                    var task = (Task)handleMethod.Invoke(handler, new[] { eventMessage, context })!;
                    await task;

                    // Acknowledge message
                    _channel.BasicAck(ea.DeliveryTag, false);
                    
                    stopwatch.Stop();
                    _logger.LogInformation(
                        "Successfully processed message with routing key: {RoutingKey} in {ElapsedMilliseconds}ms", 
                        routingKey, stopwatch.ElapsedMilliseconds);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message with routing key: {RoutingKey}", routingKey);
                
                // Reject message and requeue based on retry policy
                var requeue = ShouldRequeue(ea.BasicProperties);
                _channel.BasicNack(ea.DeliveryTag, false, requeue);
                
                if (!requeue)
                {
                    _logger.LogWarning("Message with routing key {RoutingKey} sent to DLQ", routingKey);
                }
            }
        };

        consumer.ConsumerCancelled += async (sender, ea) =>
        {
            _logger.LogWarning("Consumer cancelled for queue: {QueueName}", _queueName);
            await Task.CompletedTask;
        };

        consumer.Shutdown += async (sender, ea) =>
        {
            _logger.LogWarning("Consumer shutdown for queue: {QueueName}. Reason: {ShutdownReason}", 
                _queueName, ea.ReplyText);
            await Task.CompletedTask;
        };

        // Start consuming
        _consumerTag = _channel.BasicConsume(
            queue: _queueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Started consuming messages from queue: {QueueName}", _queueName);

        // Keep the consumer alive
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private bool ShouldRequeue(IBasicProperties? properties)
    {
        if (properties?.Headers == null)
            return true;

        // Check retry count
        if (properties.Headers.TryGetValue("x-retry-count", out var retryCountObj) && 
            retryCountObj is byte[] retryCountBytes)
        {
            var retryCount = int.Parse(Encoding.UTF8.GetString(retryCountBytes));
            return retryCount < 3; // Max 3 retries
        }

        return true;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping MessageConsumerService for queue: {QueueName}", _queueName);

        if (_channel != null && _consumerTag != null)
        {
            _channel.BasicCancel(_consumerTag);
            _channel.Close();
            _channel.Dispose();
        }

        await base.StopAsync(cancellationToken);
    }
}