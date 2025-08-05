using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ECommerceHub.Shared.Infrastructure.Messaging.Connection;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using ECommerceHub.Shared.Infrastructure.Messaging.Resilience;

namespace ECommerceHub.Shared.Infrastructure.Messaging;

/// <summary>
/// Enhanced message consumer service with comprehensive error handling, circuit breakers, and monitoring
/// </summary>
public class EnhancedMessageConsumerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<EnhancedMessageConsumerService> _logger;
    private readonly IRabbitMqConnectionManager _connectionManager;
    private readonly CircuitBreakerPolicy _circuitBreakerPolicy;
    private readonly RetryPolicy _retryPolicy;
    private readonly RabbitMqConfiguration _configuration;
    private readonly string _queueName;
    private readonly Dictionary<string, Type> _eventTypeMapping;
    private readonly Dictionary<string, object> _metrics;
    
    private IModel? _channel;
    private string? _consumerTag;
    private readonly CancellationTokenSource _cancellationTokenSource = new();

    public EnhancedMessageConsumerService(
        IServiceProvider serviceProvider,
        ILogger<EnhancedMessageConsumerService> logger,
        IRabbitMqConnectionManager connectionManager,
        CircuitBreakerPolicy circuitBreakerPolicy,
        RetryPolicy retryPolicy,
        IOptions<RabbitMqConfiguration> configuration,
        string queueName,
        Dictionary<string, Type> eventTypeMapping)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        _circuitBreakerPolicy = circuitBreakerPolicy ?? throw new ArgumentNullException(nameof(circuitBreakerPolicy));
        _retryPolicy = retryPolicy ?? throw new ArgumentNullException(nameof(retryPolicy));
        _configuration = configuration.Value ?? throw new ArgumentNullException(nameof(configuration));
        _queueName = queueName ?? throw new ArgumentNullException(nameof(queueName));
        _eventTypeMapping = eventTypeMapping ?? throw new ArgumentNullException(nameof(eventTypeMapping));
        
        _metrics = new Dictionary<string, object>
        {
            ["messages_processed"] = 0L,
            ["messages_failed"] = 0L,
            ["last_processed_at"] = DateTime.MinValue,
            ["last_error_at"] = DateTime.MinValue,
            ["consumer_started_at"] = DateTime.UtcNow,
            ["circuit_breaker_state"] = "Closed"
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting Enhanced MessageConsumerService for queue: {QueueName}", _queueName);

        var combinedToken = CancellationTokenSource.CreateLinkedTokenSource(
            stoppingToken, _cancellationTokenSource.Token).Token;

        while (!combinedToken.IsCancellationRequested)
        {
            try
            {
                await _circuitBreakerPolicy.ExecuteAsync(async () =>
                {
                    await StartConsumingAsync(combinedToken);
                }, combinedToken);
            }
            catch (OperationCanceledException) when (combinedToken.IsCancellationRequested)
            {
                _logger.LogInformation("MessageConsumerService for queue {QueueName} was cancelled", _queueName);
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MessageConsumerService for queue {QueueName}. Retrying in 5 seconds...", _queueName);
                _metrics["last_error_at"] = DateTime.UtcNow;
                _metrics["circuit_breaker_state"] = "Open";
                
                await Task.Delay(5000, combinedToken);
            }
        }
    }

    private async Task StartConsumingAsync(CancellationToken cancellationToken)
    {
        var connection = _connectionManager.GetConnection();
        _channel = connection.CreateModel();

        // Configure channel with enhanced settings
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);
        _channel.ConfirmSelect(); // Enable publisher confirms for reliability

        // Create enhanced consumer
        var consumer = new AsyncEventingBasicConsumer(_channel);
        
        consumer.Received += async (sender, ea) =>
        {
            await HandleMessageWithResilience(ea, cancellationToken);
        };

        consumer.ConsumerCancelled += async (sender, ea) =>
        {
            _logger.LogWarning("Consumer cancelled for queue: {QueueName}. Reason: {Reason}", 
                _queueName, ea.ConsumerTags?.FirstOrDefault());
            await Task.CompletedTask;
        };

        consumer.Shutdown += async (sender, ea) =>
        {
            _logger.LogWarning("Consumer shutdown for queue: {QueueName}. Reason: {ShutdownReason}", 
                _queueName, ea.ReplyText);
            await Task.CompletedTask;
        };

        // Start consuming with enhanced error handling
        _consumerTag = _channel.BasicConsume(
            queue: _queueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Started consuming messages from queue: {QueueName} with consumer tag: {ConsumerTag}", 
            _queueName, _consumerTag);

        _metrics["circuit_breaker_state"] = "Closed";

        // Keep the consumer alive
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    private async Task HandleMessageWithResilience(BasicDeliverEventArgs args, CancellationToken cancellationToken)
    {
        var correlationId = args.BasicProperties?.CorrelationId ?? Guid.NewGuid().ToString();
        var deliveryTag = args.DeliveryTag;
        var routingKey = args.RoutingKey;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            await _retryPolicy.ExecuteAsync(async () =>
            {
                await ProcessMessage(args, cancellationToken);
            }, RetryPolicy.IsRetryableException, cancellationToken);

            // Acknowledge successful processing
            _channel?.BasicAck(deliveryTag, multiple: false);
            
            // Update metrics
            _metrics["messages_processed"] = (long)_metrics["messages_processed"] + 1;
            _metrics["last_processed_at"] = DateTime.UtcNow;
            
            stopwatch.Stop();
            _logger.LogDebug("Successfully processed message with routing key: {RoutingKey} in {ElapsedMs}ms", 
                routingKey, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to process message with routing key: {RoutingKey} after retries. Processing time: {ElapsedMs}ms", 
                routingKey, stopwatch.ElapsedMilliseconds);

            await HandleMessageFailure(args, ex);
        }
    }

    private async Task ProcessMessage(BasicDeliverEventArgs args, CancellationToken cancellationToken)
    {
        var routingKey = args.RoutingKey;
        var correlationId = args.BasicProperties?.CorrelationId ?? Guid.NewGuid().ToString();

        _logger.LogDebug("Processing message with routing key: {RoutingKey}, correlation ID: {CorrelationId}", 
            routingKey, correlationId);

        // Find handler type based on routing key
        if (!_eventTypeMapping.TryGetValue(routingKey, out var eventType))
        {
            throw new InvalidOperationException($"No handler found for routing key: {routingKey}");
        }

        // Get message body and deserialize
        var messageBody = Encoding.UTF8.GetString(args.Body.ToArray());
        var eventMessage = JsonSerializer.Deserialize(messageBody, eventType, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        if (eventMessage == null)
        {
            throw new InvalidOperationException($"Failed to deserialize message for routing key: {routingKey}");
        }

        // Create enhanced message context
        var context = new MessageContext
        {
            CorrelationId = correlationId,
            RoutingKey = routingKey,
            Exchange = args.Exchange,
            ReceivedAt = DateTime.UtcNow,
            Headers = args.BasicProperties?.Headers?.ToDictionary(
                kvp => kvp.Key, 
                kvp => kvp.Value switch
                {
                    byte[] bytes => (object)Encoding.UTF8.GetString(bytes),
                    _ => kvp.Value ?? string.Empty
                }) ?? new Dictionary<string, object>(),
            ReplyTo = args.BasicProperties?.ReplyTo,
            DeliveryTag = args.DeliveryTag
        };

        // Add processing metadata
        context.Headers["x-processed-at"] = DateTime.UtcNow.ToString("O");
        context.Headers["x-processor"] = Environment.MachineName;
        context.Headers["x-consumer-id"] = _consumerTag ?? "unknown";

        // Process message with scoped handler
        using var scope = _serviceProvider.CreateScope();
        var handlerInterfaceType = typeof(IMessageHandler<>).MakeGenericType(eventType);
        var handler = scope.ServiceProvider.GetService(handlerInterfaceType);

        if (handler == null)
        {
            throw new InvalidOperationException($"No handler registered for type: {eventType.Name}");
        }

        var handleMethod = handlerInterfaceType.GetMethod("HandleAsync");
        if (handleMethod == null)
        {
            throw new InvalidOperationException($"HandleAsync method not found on handler for type: {eventType.Name}");
        }

        var task = (Task)handleMethod.Invoke(handler, new[] { eventMessage, context })!;
        await task;

        _logger.LogDebug("Successfully handled message {MessageType} with correlation ID {CorrelationId}",
            eventType.Name, correlationId);
    }

    private async Task HandleMessageFailure(BasicDeliverEventArgs args, Exception exception)
    {
        var correlationId = args.BasicProperties?.CorrelationId ?? "unknown";
        var routingKey = args.RoutingKey;
        var retryCount = GetRetryCount(args.BasicProperties?.Headers);
        var maxRetries = _configuration.MaxRetryAttempts;

        _metrics["messages_failed"] = (long)_metrics["messages_failed"] + 1;
        _metrics["last_error_at"] = DateTime.UtcNow;

        if (retryCount < maxRetries)
        {
            // Requeue with incremented retry count and exponential backoff
            await RequeueWithBackoff(args, retryCount + 1, exception);
            _channel?.BasicAck(args.DeliveryTag, multiple: false);
            
            _logger.LogWarning("Requeued message with correlation ID {CorrelationId}, retry {RetryCount}/{MaxRetries}",
                correlationId, retryCount + 1, maxRetries);
        }
        else
        {
            // Send to dead letter queue
            await SendToDeadLetterQueue(args, exception);
            _channel?.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
            
            _logger.LogError("Message with correlation ID {CorrelationId} exceeded max retries and sent to DLQ. Exception: {Exception}",
                correlationId, exception.Message);
        }
    }

    private async Task RequeueWithBackoff(BasicDeliverEventArgs args, int retryCount, Exception exception)
    {
        // Calculate exponential backoff delay
        var baseDelay = TimeSpan.FromMilliseconds(_configuration.RetryDelayMilliseconds);
        var delay = TimeSpan.FromMilliseconds(baseDelay.TotalMilliseconds * Math.Pow(2, retryCount - 1));
        var maxDelay = TimeSpan.FromMinutes(5); // Cap at 5 minutes
        delay = delay > maxDelay ? maxDelay : delay;

        // Add jitter to prevent thundering herd
        var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, (int)(delay.TotalMilliseconds * 0.1)));
        delay = delay.Add(jitter);

        await Task.Delay(delay);

        // Publish back to the same exchange with updated headers
        var properties = _channel!.CreateBasicProperties();
        properties.Persistent = args.BasicProperties?.Persistent ?? true;
        properties.CorrelationId = args.BasicProperties?.CorrelationId;
        properties.MessageId = args.BasicProperties?.MessageId;

        var headers = new Dictionary<string, object>(args.BasicProperties?.Headers ?? new Dictionary<string, object>())
        {
            ["x-retry-count"] = retryCount,
            ["x-retried-at"] = DateTime.UtcNow.ToString("O"),
            ["x-last-exception"] = exception.Message,
            ["x-exception-type"] = exception.GetType().Name
        };
        properties.Headers = headers;

        _channel.BasicPublish(
            exchange: args.Exchange,
            routingKey: args.RoutingKey,
            basicProperties: properties,
            body: args.Body);
    }

    private async Task SendToDeadLetterQueue(BasicDeliverEventArgs args, Exception exception)
    {
        try
        {
            var dlqProperties = _channel!.CreateBasicProperties();
            dlqProperties.Persistent = true;
            dlqProperties.CorrelationId = args.BasicProperties?.CorrelationId;
            dlqProperties.MessageId = args.BasicProperties?.MessageId;

            var dlqHeaders = new Dictionary<string, object>(args.BasicProperties?.Headers ?? new Dictionary<string, object>())
            {
                ["x-death-reason"] = "max-retries-exceeded",
                ["x-death-timestamp"] = DateTime.UtcNow.ToString("O"),
                ["x-original-exchange"] = args.Exchange,
                ["x-original-routing-key"] = args.RoutingKey,
                ["x-final-exception"] = exception.Message,
                ["x-exception-type"] = exception.GetType().Name,
                ["x-exception-stack-trace"] = exception.StackTrace ?? string.Empty
            };
            dlqProperties.Headers = dlqHeaders;

            // Send to dead letter exchange
            _channel.BasicPublish(
                exchange: "ecommerce.dlx",
                routingKey: "dlq",
                basicProperties: dlqProperties,
                body: args.Body);

            _logger.LogWarning("Sent message to DLQ with correlation ID {CorrelationId}",
                args.BasicProperties?.CorrelationId);
        }
        catch (Exception dlqException)
        {
            _logger.LogError(dlqException, "Failed to send message to DLQ with correlation ID {CorrelationId}",
                args.BasicProperties?.CorrelationId);
        }

        await Task.CompletedTask;
    }

    private static int GetRetryCount(IDictionary<string, object>? headers)
    {
        if (headers?.TryGetValue("x-retry-count", out var retryCountObj) == true)
        {
            return retryCountObj switch
            {
                int count => count,
                string countStr when int.TryParse(countStr, out var parsed) => parsed,
                byte[] bytes when int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
                _ => 0
            };
        }
        return 0;
    }

    /// <summary>
    /// Gets consumer metrics for monitoring
    /// </summary>
    public IReadOnlyDictionary<string, object> GetMetrics()
    {
        return _metrics.AsReadOnly();
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping Enhanced MessageConsumerService for queue: {QueueName}", _queueName);

        _cancellationTokenSource.Cancel();

        if (_channel != null && _consumerTag != null)
        {
            try
            {
                _channel.BasicCancel(_consumerTag);
                _channel.Close();
                _channel.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error stopping consumer for queue {QueueName}", _queueName);
            }
        }

        await base.StopAsync(cancellationToken);
        _logger.LogInformation("Enhanced MessageConsumerService for queue {QueueName} stopped", _queueName);
    }

    public override void Dispose()
    {
        _cancellationTokenSource?.Dispose();
        base.Dispose();
    }
}