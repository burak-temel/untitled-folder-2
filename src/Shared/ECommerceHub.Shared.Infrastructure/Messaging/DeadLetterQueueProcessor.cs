using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ECommerceHub.Shared.Infrastructure.Messaging.Connection;
using ECommerceHub.Shared.Infrastructure.Messaging.Monitoring;

namespace ECommerceHub.Shared.Infrastructure.Messaging;

/// <summary>
/// Configuration for dead letter queue processing
/// </summary>
public class DeadLetterQueueConfiguration
{
    public const string SectionName = "DeadLetterQueue";
    
    public bool EnableProcessing { get; set; } = true;
    public bool EnableReprocessing { get; set; } = false;
    public int ProcessingIntervalSeconds { get; set; } = 30;
    public int MaxReprocessAttempts { get; set; } = 3;
    public string NotificationEmailAddress { get; set; } = string.Empty;
    public bool EnableAlerts { get; set; } = true;
    public int AlertThreshold { get; set; } = 10; // Alert when DLQ has more than 10 messages
}

/// <summary>
/// Represents a dead letter message entry
/// </summary>
public class DeadLetterMessage
{
    public string CorrelationId { get; set; } = string.Empty;
    public string OriginalExchange { get; set; } = string.Empty;
    public string OriginalRoutingKey { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public string DeathReason { get; set; } = string.Empty;
    public string ExceptionMessage { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
    public DateTime DeathTimestamp { get; set; }
    public DateTime OriginalTimestamp { get; set; }
    public int RetryCount { get; set; }
    public string MessageBody { get; set; } = string.Empty;
    public Dictionary<string, object> Headers { get; set; } = new();
    public Dictionary<string, object> Properties { get; set; } = new();
}

/// <summary>
/// Interface for dead letter queue processing
/// </summary>
public interface IDeadLetterQueueProcessor
{
    Task<IEnumerable<DeadLetterMessage>> GetDeadLetterMessages(int limit = 100);
    Task<bool> ReprocessMessage(string correlationId, string targetExchange, string targetRoutingKey);
    Task<bool> ReprocessAllMessages(string messageType);
    Task<int> PurgeOldMessages(TimeSpan olderThan);
    Task<Dictionary<string, int>> GetDeadLetterStatistics();
}

/// <summary>
/// Background service that processes dead letter queue messages
/// </summary>
public class DeadLetterQueueProcessor : BackgroundService, IDeadLetterQueueProcessor
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DeadLetterQueueProcessor> _logger;
    private readonly IRabbitMqConnectionManager _connectionManager;
    private readonly IMessageFlowMonitor _messageFlowMonitor;
    private readonly DeadLetterQueueConfiguration _configuration;
    private readonly List<DeadLetterMessage> _deadLetterMessages = new();
    private readonly object _messagesLock = new();
    
    private IModel? _channel;
    private string? _consumerTag;

    public DeadLetterQueueProcessor(
        IServiceProvider serviceProvider,
        ILogger<DeadLetterQueueProcessor> logger,
        IRabbitMqConnectionManager connectionManager,
        IMessageFlowMonitor messageFlowMonitor,
        IOptions<DeadLetterQueueConfiguration> configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        _messageFlowMonitor = messageFlowMonitor ?? throw new ArgumentNullException(nameof(messageFlowMonitor));
        _configuration = configuration.Value ?? throw new ArgumentNullException(nameof(configuration));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.EnableProcessing)
        {
            _logger.LogInformation("Dead Letter Queue processing is disabled");
            return;
        }

        _logger.LogInformation("Starting Dead Letter Queue Processor");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessDeadLetterQueue(stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(_configuration.ProcessingIntervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Dead Letter Queue Processor was cancelled");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Dead Letter Queue Processor. Retrying in {IntervalSeconds} seconds...", 
                    _configuration.ProcessingIntervalSeconds);
                await Task.Delay(TimeSpan.FromSeconds(_configuration.ProcessingIntervalSeconds), stoppingToken);
            }
        }
    }

    private async Task ProcessDeadLetterQueue(CancellationToken cancellationToken)
    {
        var connection = _connectionManager.GetConnection();
        _channel = connection.CreateModel();

        // Get current DLQ message count
        var queueInfo = _channel.QueueDeclarePassive("dead.letter.queue");
        var messageCount = queueInfo.MessageCount;

        _logger.LogDebug("Dead Letter Queue contains {MessageCount} messages", messageCount);

        if (messageCount == 0)
        {
            return;
        }

        // Alert if threshold exceeded
        if (_configuration.EnableAlerts && messageCount > _configuration.AlertThreshold)
        {
            await SendAlert($"Dead Letter Queue has {messageCount} messages, exceeding threshold of {_configuration.AlertThreshold}");
        }

        // Create consumer for DLQ monitoring
        var consumer = new EventingBasicConsumer(_channel);
        var processedMessages = new List<DeadLetterMessage>();

        consumer.Received += (sender, ea) =>
        {
            try
            {
                var deadLetterMessage = ProcessDeadLetterMessage(ea);
                processedMessages.Add(deadLetterMessage);

                // Acknowledge the message (removes from DLQ)
                _channel.BasicAck(ea.DeliveryTag, false);

                _logger.LogDebug("Processed dead letter message: {CorrelationId}, Reason: {DeathReason}",
                    deadLetterMessage.CorrelationId, deadLetterMessage.DeathReason);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing dead letter message");
                _channel.BasicNack(ea.DeliveryTag, false, true); // Requeue
            }
        };

        // Consume messages with manual acknowledge
        _consumerTag = _channel.BasicConsume(
            queue: "dead.letter.queue",
            autoAck: false,
            consumer: consumer);

        // Let it process for a short time
        await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);

        // Cancel consumer
        if (_consumerTag != null)
        {
            _channel.BasicCancel(_consumerTag);
        }

        // Store processed messages
        if (processedMessages.Any())
        {
            lock (_messagesLock)
            {
                _deadLetterMessages.AddRange(processedMessages);
                
                // Keep only recent messages to prevent memory issues
                if (_deadLetterMessages.Count > 1000)
                {
                    _deadLetterMessages.RemoveRange(0, _deadLetterMessages.Count - 1000);
                }
            }

            _logger.LogInformation("Processed {Count} dead letter messages", processedMessages.Count);
        }

        _channel.Close();
        _channel.Dispose();
    }

    private DeadLetterMessage ProcessDeadLetterMessage(BasicDeliverEventArgs ea)
    {
        var headers = ea.BasicProperties?.Headers ?? new Dictionary<string, object>();
        var messageBody = Encoding.UTF8.GetString(ea.Body.ToArray());

        var deadLetterMessage = new DeadLetterMessage
        {
            CorrelationId = ea.BasicProperties?.CorrelationId ?? Guid.NewGuid().ToString(),
            MessageBody = messageBody,
            DeathTimestamp = DateTime.UtcNow,
            Headers = headers.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
            Properties = new Dictionary<string, object>
            {
                ["MessageId"] = ea.BasicProperties?.MessageId ?? string.Empty,
                ["Timestamp"] = ea.BasicProperties?.Timestamp.ToString() ?? string.Empty,
                ["Expiration"] = ea.BasicProperties?.Expiration ?? string.Empty,
                ["Priority"] = ea.BasicProperties?.Priority ?? 0,
                ["DeliveryMode"] = ea.BasicProperties?.DeliveryMode ?? 0
            }
        };

        // Extract information from headers
        deadLetterMessage.OriginalExchange = GetHeaderValue(headers, "x-original-exchange");
        deadLetterMessage.OriginalRoutingKey = GetHeaderValue(headers, "x-original-routing-key");
        deadLetterMessage.DeathReason = GetHeaderValue(headers, "x-death-reason");
        deadLetterMessage.ExceptionMessage = GetHeaderValue(headers, "x-final-exception");
        deadLetterMessage.ExceptionType = GetHeaderValue(headers, "x-exception-type");
        deadLetterMessage.MessageType = GetHeaderValue(headers, "x-message-type");

        if (DateTime.TryParse(GetHeaderValue(headers, "x-death-timestamp"), out var deathTime))
        {
            deadLetterMessage.DeathTimestamp = deathTime;
        }

        if (int.TryParse(GetHeaderValue(headers, "x-retry-count"), out var retryCount))
        {
            deadLetterMessage.RetryCount = retryCount;
        }

        // Track in monitoring
        _ = Task.Run(async () =>
        {
            await _messageFlowMonitor.TrackMessageDeadLettered(
                deadLetterMessage.CorrelationId, 
                deadLetterMessage.DeathReason);
        });

        return deadLetterMessage;
    }

    private static string GetHeaderValue(IDictionary<string, object> headers, string key)
    {
        if (headers.TryGetValue(key, out var value))
        {
            return value switch
            {
                string stringValue => stringValue,
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                _ => value?.ToString() ?? string.Empty
            };
        }
        return string.Empty;
    }

    public async Task<IEnumerable<DeadLetterMessage>> GetDeadLetterMessages(int limit = 100)
    {
        lock (_messagesLock)
        {
            return _deadLetterMessages
                .OrderByDescending(msg => msg.DeathTimestamp)
                .Take(limit)
                .ToList();
        }
    }

    public async Task<bool> ReprocessMessage(string correlationId, string targetExchange, string targetRoutingKey)
    {
        if (!_configuration.EnableReprocessing)
        {
            _logger.LogWarning("Message reprocessing is disabled");
            return false;
        }

        DeadLetterMessage? message;
        lock (_messagesLock)
        {
            message = _deadLetterMessages.FirstOrDefault(msg => msg.CorrelationId == correlationId);
        }

        if (message == null)
        {
            _logger.LogWarning("Dead letter message with correlation ID {CorrelationId} not found", correlationId);
            return false;
        }

        if (message.RetryCount >= _configuration.MaxReprocessAttempts)
        {
            _logger.LogWarning("Message {CorrelationId} has exceeded max reprocess attempts ({MaxAttempts})",
                correlationId, _configuration.MaxReprocessAttempts);
            return false;
        }

        try
        {
            var connection = _connectionManager.GetConnection();
            using var channel = connection.CreateModel();

            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.CorrelationId = correlationId;
            properties.MessageId = Guid.NewGuid().ToString();
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            var headers = new Dictionary<string, object>(message.Headers)
            {
                ["x-reprocessed"] = true,
                ["x-reprocessed-at"] = DateTime.UtcNow.ToString("O"),
                ["x-reprocess-attempt"] = message.RetryCount + 1,
                ["x-original-dlq-reason"] = message.DeathReason
            };
            properties.Headers = headers;

            var body = Encoding.UTF8.GetBytes(message.MessageBody);

            channel.BasicPublish(
                exchange: targetExchange,
                routingKey: targetRoutingKey,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Reprocessed message {CorrelationId} to {Exchange}/{RoutingKey}",
                correlationId, targetExchange, targetRoutingKey);

            // Update retry count
            message.RetryCount++;

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reprocess message {CorrelationId}", correlationId);
            return false;
        }
    }

    public async Task<bool> ReprocessAllMessages(string messageType)
    {
        if (!_configuration.EnableReprocessing)
        {
            _logger.LogWarning("Message reprocessing is disabled");
            return false;
        }

        IEnumerable<DeadLetterMessage> messagesToReprocess;
        lock (_messagesLock)
        {
            messagesToReprocess = _deadLetterMessages
                .Where(msg => msg.MessageType.Equals(messageType, StringComparison.OrdinalIgnoreCase) &&
                             msg.RetryCount < _configuration.MaxReprocessAttempts)
                .ToList();
        }

        var successCount = 0;
        foreach (var message in messagesToReprocess)
        {
            var success = await ReprocessMessage(
                message.CorrelationId, 
                message.OriginalExchange, 
                message.OriginalRoutingKey);
            
            if (success)
            {
                successCount++;
            }
        }

        _logger.LogInformation("Reprocessed {SuccessCount}/{TotalCount} messages of type {MessageType}",
            successCount, messagesToReprocess.Count(), messageType);

        return successCount > 0;
    }

    public async Task<int> PurgeOldMessages(TimeSpan olderThan)
    {
        var cutoffTime = DateTime.UtcNow.Subtract(olderThan);
        int removedCount;

        lock (_messagesLock)
        {
            var messagesToRemove = _deadLetterMessages
                .Where(msg => msg.DeathTimestamp < cutoffTime)
                .ToList();

            foreach (var message in messagesToRemove)
            {
                _deadLetterMessages.Remove(message);
            }

            removedCount = messagesToRemove.Count;
        }

        if (removedCount > 0)
        {
            _logger.LogInformation("Purged {Count} old dead letter messages older than {OlderThan}",
                removedCount, olderThan);
        }

        return removedCount;
    }

    public async Task<Dictionary<string, int>> GetDeadLetterStatistics()
    {
        lock (_messagesLock)
        {
            var stats = new Dictionary<string, int>
            {
                ["total_messages"] = _deadLetterMessages.Count,
                ["unique_message_types"] = _deadLetterMessages.Select(msg => msg.MessageType).Distinct().Count(),
                ["messages_last_hour"] = _deadLetterMessages.Count(msg => msg.DeathTimestamp > DateTime.UtcNow.AddHours(-1)),
                ["messages_last_day"] = _deadLetterMessages.Count(msg => msg.DeathTimestamp > DateTime.UtcNow.AddDays(-1))
            };

            // Add per-message-type statistics
            var messageTypeCounts = _deadLetterMessages
                .GroupBy(msg => msg.MessageType)
                .ToDictionary(group => $"type_{group.Key}", group => group.Count());

            foreach (var kvp in messageTypeCounts)
            {
                stats[kvp.Key] = kvp.Value;
            }

            return stats;
        }
    }

    private async Task SendAlert(string message)
    {
        try
        {
            _logger.LogWarning("DLQ Alert: {Message}", message);

            // Here you would integrate with your notification system
            // For example, send email, Slack message, etc.
            
            // Placeholder for notification integration
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send DLQ alert");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping Dead Letter Queue Processor");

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
                _logger.LogWarning(ex, "Error stopping DLQ processor");
            }
        }

        await base.StopAsync(cancellationToken);
        _logger.LogInformation("Dead Letter Queue Processor stopped");
    }
}