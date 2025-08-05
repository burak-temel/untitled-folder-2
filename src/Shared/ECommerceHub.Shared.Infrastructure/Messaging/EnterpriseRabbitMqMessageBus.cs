using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Collections.Concurrent;
using System.Text;
using ECommerceHub.Shared.Infrastructure.Messaging.Connection;
using ECommerceHub.Shared.Infrastructure.Messaging.Resilience;

namespace ECommerceHub.Shared.Infrastructure.Messaging;

/// <summary>
/// Enterprise-grade RabbitMQ message bus with full RPC support, retry policies, and circuit breakers
/// </summary>
public class EnterpriseRabbitMqMessageBus : IMessageBus, IDisposable
{
    private readonly IRabbitMqConnectionManager _connectionManager;
    private readonly RetryPolicy _retryPolicy;
    private readonly CircuitBreakerPolicy _circuitBreakerPolicy;
    private readonly ILogger<EnterpriseRabbitMqMessageBus> _logger;
    private readonly RabbitMqConfiguration _configuration;
    
    private readonly ConcurrentDictionary<string, RpcRequest> _pendingRpcRequests = new();
    private readonly ConcurrentDictionary<string, EventingBasicConsumer> _consumers = new();
    private IModel? _rpcResponseChannel;
    private string? _rpcResponseQueueName;
    private bool _disposed = false;

    public EnterpriseRabbitMqMessageBus(
        IRabbitMqConnectionManager connectionManager,
        RetryPolicy retryPolicy,
        CircuitBreakerPolicy circuitBreakerPolicy,
        IOptions<RabbitMqConfiguration> configuration,
        ILogger<EnterpriseRabbitMqMessageBus> logger)
    {
        _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        _retryPolicy = retryPolicy ?? throw new ArgumentNullException(nameof(retryPolicy));
        _circuitBreakerPolicy = circuitBreakerPolicy ?? throw new ArgumentNullException(nameof(circuitBreakerPolicy));
        _configuration = configuration.Value ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeRpcResponseHandling();
    }

    public async Task PublishAsync<T>(T message, string exchange, string routingKey, CancellationToken cancellationToken = default) where T : class
    {
        await PublishAsync(message, exchange, routingKey, null, cancellationToken);
    }

    public async Task PublishAsync<T>(T message, string exchange, string routingKey, MessageProperties? properties, CancellationToken cancellationToken = default) where T : class
    {
        await _circuitBreakerPolicy.ExecuteAsync(async () =>
        {
            await _retryPolicy.ExecuteAsync(async () =>
            {
                await PublishMessageInternal(message, exchange, routingKey, properties, cancellationToken);
            }, RetryPolicy.IsRetryableException, cancellationToken);
        }, cancellationToken);
    }

    public async Task SubscribeAsync<T>(string queueName, Func<T, MessageContext, Task> handler, CancellationToken cancellationToken = default) where T : class
    {
        await _circuitBreakerPolicy.ExecuteAsync(async () =>
        {
            await _retryPolicy.ExecuteAsync(async () =>
            {
                await SubscribeInternal(queueName, handler, cancellationToken);
            }, RetryPolicy.IsRetryableException, cancellationToken);
        }, cancellationToken);
    }

    public async Task<TResponse> RequestAsync<TRequest, TResponse>(
        TRequest request, 
        string exchange, 
        string routingKey, 
        TimeSpan? timeout = null, 
        CancellationToken cancellationToken = default) 
        where TRequest : class 
        where TResponse : class
    {
        return await _circuitBreakerPolicy.ExecuteAsync(async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                return await RequestInternal<TRequest, TResponse>(request, exchange, routingKey, timeout, cancellationToken);
            }, RetryPolicy.IsRetryableException, cancellationToken);
        }, cancellationToken);
    }

    private async Task PublishMessageInternal<T>(T message, string exchange, string routingKey, MessageProperties? properties, CancellationToken cancellationToken) where T : class
    {
        var channel = _connectionManager.GetChannel();
        
        try
        {
            var correlationId = properties?.CorrelationId ?? Guid.NewGuid().ToString();
            var messageBody = JsonConvert.SerializeObject(message, new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.Objects,
                DateTimeZoneHandling = DateTimeZoneHandling.Utc
            });
            var body = Encoding.UTF8.GetBytes(messageBody);

            var basicProperties = channel.CreateBasicProperties();
            basicProperties.Persistent = properties?.Persistent ?? true;
            basicProperties.CorrelationId = correlationId;
            basicProperties.MessageId = Guid.NewGuid().ToString();
            basicProperties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            basicProperties.Priority = (byte)(properties?.Priority ?? 0);

            // Add custom headers
            basicProperties.Headers = new Dictionary<string, object>(properties?.Headers ?? new Dictionary<string, object>())
            {
                ["x-message-type"] = typeof(T).Name,
                ["x-published-at"] = DateTime.UtcNow.ToString("O"),
                ["x-publisher"] = Environment.MachineName
            };

            if (!string.IsNullOrEmpty(properties?.ReplyTo))
            {
                basicProperties.ReplyTo = properties.ReplyTo;
            }

            if (properties?.Expiration.HasValue == true)
            {
                var ttl = properties.Expiration.Value - DateTime.UtcNow;
                if (ttl.TotalMilliseconds > 0)
                {
                    basicProperties.Expiration = ((int)ttl.TotalMilliseconds).ToString();
                }
            }

            channel.BasicPublish(
                exchange: exchange,
                routingKey: routingKey,
                basicProperties: basicProperties,
                body: body);

            _logger.LogDebug("Published message {MessageType} to {Exchange}/{RoutingKey} with correlation ID {CorrelationId}",
                typeof(T).Name, exchange, routingKey, correlationId);

            await Task.CompletedTask;
        }
        finally
        {
            _connectionManager.ReturnChannel(channel);
        }
    }

    private async Task SubscribeInternal<T>(string queueName, Func<T, MessageContext, Task> handler, CancellationToken cancellationToken) where T : class
    {
        var channel = _connectionManager.GetChannel();
        
        // Set prefetch count for better load distribution
        channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

        var consumer = new EventingBasicConsumer(channel);
        var consumerId = Guid.NewGuid().ToString();
        
        consumer.Received += async (sender, args) =>
        {
            await HandleMessage<T>(handler, channel, args, consumerId);
        };

        consumer.Shutdown += (sender, args) =>
        {
            _logger.LogWarning("Consumer {ConsumerId} for queue {QueueName} shutdown: {Reason}", 
                consumerId, queueName, args.ReplyText);
        };

        var consumerTag = channel.BasicConsume(
            queue: queueName,
            autoAck: false,
            consumer: consumer);

        _consumers.TryAdd(consumerId, consumer);

        _logger.LogInformation("Started consuming messages from {QueueName} with consumer {ConsumerId}", 
            queueName, consumerId);

        await Task.CompletedTask;
    }

    private async Task<TResponse> RequestInternal<TRequest, TResponse>(
        TRequest request, 
        string exchange, 
        string routingKey, 
        TimeSpan? timeout, 
        CancellationToken cancellationToken) 
        where TRequest : class 
        where TResponse : class
    {
        var correlationId = Guid.NewGuid().ToString();
        var requestTimeout = timeout ?? TimeSpan.FromSeconds(_configuration.DefaultRequestTimeoutSeconds);
        
        var rpcRequest = new RpcRequest
        {
            CorrelationId = correlationId,
            RequestedAt = DateTime.UtcNow,
            Timeout = requestTimeout,
            TaskCompletionSource = new TaskCompletionSource<object>()
        };

        _pendingRpcRequests.TryAdd(correlationId, rpcRequest);

        try
        {
            // Publish the request with reply-to queue
            var properties = new MessageProperties
            {
                CorrelationId = correlationId,
                ReplyTo = _rpcResponseQueueName,
                Expiration = DateTime.UtcNow.Add(requestTimeout)
            };

            await PublishMessageInternal(request, exchange, routingKey, properties, cancellationToken);

            // Wait for response with timeout
            using var timeoutCts = new CancellationTokenSource(requestTimeout);
            using var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            try
            {
                var response = await rpcRequest.TaskCompletionSource.Task.WaitAsync(combinedCts.Token);
                
                if (response is TResponse typedResponse)
                {
                    return typedResponse;
                }
                
                throw new InvalidOperationException($"Received response of type {response?.GetType().Name} but expected {typeof(TResponse).Name}");
            }
            catch (OperationCanceledException) when (timeoutCts.Token.IsCancellationRequested)
            {
                throw new TimeoutException($"RPC request timed out after {requestTimeout.TotalSeconds} seconds");
            }
        }
        finally
        {
            _pendingRpcRequests.TryRemove(correlationId, out _);
        }
    }

    private async Task HandleMessage<T>(
        Func<T, MessageContext, Task> handler, 
        IModel channel, 
        BasicDeliverEventArgs args, 
        string consumerId) where T : class
    {
        var correlationId = args.BasicProperties.CorrelationId;
        var deliveryTag = args.DeliveryTag;

        try
        {
            var messageBody = Encoding.UTF8.GetString(args.Body.ToArray());
            var message = JsonConvert.DeserializeObject<T>(messageBody, new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.Objects,
                DateTimeZoneHandling = DateTimeZoneHandling.Utc
            });

            if (message != null)
            {
                var context = new MessageContext
                {
                    CorrelationId = correlationId,
                    ReplyTo = args.BasicProperties.ReplyTo,
                    Headers = args.BasicProperties.Headers as Dictionary<string, object> ?? new Dictionary<string, object>(),
                    Exchange = args.Exchange,
                    RoutingKey = args.RoutingKey,
                    DeliveryTag = deliveryTag,
                    ReceivedAt = DateTime.UtcNow
                };

                // Add processing metadata
                context.Headers["x-consumer-id"] = consumerId;
                context.Headers["x-processed-at"] = DateTime.UtcNow.ToString("O");
                context.Headers["x-processor"] = Environment.MachineName;

                await handler(message, context);
                channel.BasicAck(deliveryTag, multiple: false);

                _logger.LogDebug("Successfully processed message {MessageType} with correlation ID {CorrelationId}",
                    typeof(T).Name, correlationId);
            }
            else
            {
                _logger.LogWarning("Failed to deserialize message with correlation ID {CorrelationId}", correlationId);
                channel.BasicNack(deliveryTag, multiple: false, requeue: false); // Send to DLQ
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message with correlation ID {CorrelationId}", correlationId);
            
            // Check retry count in headers
            var retryCount = GetRetryCount(args.BasicProperties.Headers);
            var maxRetries = 3; // Could be configurable

            if (retryCount < maxRetries)
            {
                // Requeue with incremented retry count
                await RequeueWithRetryCount(channel, args, retryCount + 1);
                channel.BasicAck(deliveryTag, multiple: false);
            }
            else
            {
                // Send to dead letter queue
                channel.BasicNack(deliveryTag, multiple: false, requeue: false);
                _logger.LogError("Message with correlation ID {CorrelationId} exceeded max retries and sent to DLQ", correlationId);
            }
        }
    }

    private void InitializeRpcResponseHandling()
    {
        try
        {
            _rpcResponseChannel = _connectionManager.GetChannel();
            
            // Declare temporary queue for RPC responses
            var queueDeclareResult = _rpcResponseChannel.QueueDeclare(
                queue: "",
                durable: false,
                exclusive: true,
                autoDelete: true);
            
            _rpcResponseQueueName = queueDeclareResult.QueueName;

            var consumer = new EventingBasicConsumer(_rpcResponseChannel);
            consumer.Received += HandleRpcResponse;

            _rpcResponseChannel.BasicConsume(
                queue: _rpcResponseQueueName,
                autoAck: true,
                consumer: consumer);

            _logger.LogInformation("Initialized RPC response handling with queue {QueueName}", _rpcResponseQueueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize RPC response handling");
            throw;
        }
    }

    private void HandleRpcResponse(object? sender, BasicDeliverEventArgs args)
    {
        var correlationId = args.BasicProperties.CorrelationId;
        
        if (string.IsNullOrEmpty(correlationId) || !_pendingRpcRequests.TryGetValue(correlationId, out var rpcRequest))
        {
            _logger.LogWarning("Received RPC response with unknown correlation ID {CorrelationId}", correlationId);
            return;
        }

        try
        {
            var messageBody = Encoding.UTF8.GetString(args.Body.ToArray());
            var response = JsonConvert.DeserializeObject(messageBody, new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.Objects,
                DateTimeZoneHandling = DateTimeZoneHandling.Utc
            });

            rpcRequest.TaskCompletionSource.SetResult(response ?? new object());
            
            _logger.LogDebug("Received RPC response for correlation ID {CorrelationId}", correlationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing RPC response for correlation ID {CorrelationId}", correlationId);
            rpcRequest.TaskCompletionSource.SetException(ex);
        }
    }

    private int GetRetryCount(IDictionary<string, object>? headers)
    {
        if (headers?.TryGetValue("x-retry-count", out var retryCountObj) == true)
        {
            return retryCountObj switch
            {
                int count => count,
                string countStr when int.TryParse(countStr, out var parsed) => parsed,
                _ => 0
            };
        }
        return 0;
    }

    private async Task RequeueWithRetryCount(IModel channel, BasicDeliverEventArgs args, int retryCount)
    {
        // Publish back to the same exchange with updated retry count
        var properties = channel.CreateBasicProperties();
        properties.Persistent = args.BasicProperties.Persistent;
        properties.CorrelationId = args.BasicProperties.CorrelationId;
        
        var headers = new Dictionary<string, object>(args.BasicProperties.Headers ?? new Dictionary<string, object>())
        {
            ["x-retry-count"] = retryCount,
            ["x-retried-at"] = DateTime.UtcNow.ToString("O")
        };
        properties.Headers = headers;

        // Add delay for exponential backoff
        var delay = TimeSpan.FromSeconds(Math.Pow(2, retryCount - 1));
        await Task.Delay(delay);

        channel.BasicPublish(
            exchange: args.Exchange,
            routingKey: args.RoutingKey,
            basicProperties: properties,
            body: args.Body);

        _logger.LogWarning("Requeued message with correlation ID {CorrelationId}, retry count: {RetryCount}",
            args.BasicProperties.CorrelationId, retryCount);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _logger.LogInformation("Disposing Enterprise RabbitMQ Message Bus");

        // Dispose consumers
        foreach (var consumer in _consumers.Values)
        {
            try
            {
                // Consumer disposal is handled by channel disposal
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing consumer");
            }
        }

        // Complete any pending RPC requests
        foreach (var request in _pendingRpcRequests.Values)
        {
            try
            {
                request.TaskCompletionSource.SetCanceled();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error canceling pending RPC request");
            }
        }

        // Dispose RPC response channel
        if (_rpcResponseChannel != null)
        {
            _connectionManager.ReturnChannel(_rpcResponseChannel);
        }

        _logger.LogInformation("Enterprise RabbitMQ Message Bus disposed");
    }
}

/// <summary>
/// Represents a pending RPC request
/// </summary>
internal class RpcRequest
{
    public string CorrelationId { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public TimeSpan Timeout { get; set; }
    public TaskCompletionSource<object> TaskCompletionSource { get; set; } = new();
}