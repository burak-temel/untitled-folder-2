using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Text.Json;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Monitoring;

/// <summary>
/// Configuration for message flow monitoring
/// </summary>
public class MessageFlowMonitoringConfiguration
{
    public const string SectionName = "MessageFlowMonitoring";
    
    public bool EnableDetailedTracking { get; set; } = true;
    public bool EnablePerformanceMetrics { get; set; } = true;
    public bool EnableErrorTracking { get; set; } = true;
    public int MaxTrackedMessages { get; set; } = 10000;
    public TimeSpan MessageRetentionTime { get; set; } = TimeSpan.FromHours(24);
    public TimeSpan MetricsAggregationInterval { get; set; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// Represents a message flow entry for tracking
/// </summary>
public class MessageFlowEntry
{
    public string CorrelationId { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public string RoutingKey { get; set; } = string.Empty;
    public string Exchange { get; set; } = string.Empty;
    public string SourceService { get; set; } = string.Empty;
    public string TargetService { get; set; } = string.Empty;
    public DateTime PublishedAt { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public TimeSpan? ProcessingDuration { get; set; }
    public MessageFlowStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Message flow status enumeration
/// </summary>
public enum MessageFlowStatus
{
    Published,
    Received,
    Processing,
    Processed,
    Failed,
    DeadLetter,
    Timeout
}

/// <summary>
/// Aggregated metrics for message flows
/// </summary>
public class MessageFlowMetrics
{
    public string MessageType { get; set; } = string.Empty;
    public string RoutingKey { get; set; } = string.Empty;
    public long TotalMessages { get; set; }
    public long SuccessfulMessages { get; set; }
    public long FailedMessages { get; set; }
    public long DeadLetterMessages { get; set; }
    public double AverageProcessingTimeMs { get; set; }
    public double MaxProcessingTimeMs { get; set; }
    public double MinProcessingTimeMs { get; set; }
    public double SuccessRate { get; set; }
    public DateTime LastUpdated { get; set; }
    public Dictionary<string, long> ErrorCounts { get; set; } = new();
}

/// <summary>
/// Interface for message flow monitoring
/// </summary>
public interface IMessageFlowMonitor
{
    Task TrackMessagePublished(string correlationId, string messageType, string routingKey, string exchange, string sourceService);
    Task TrackMessageReceived(string correlationId, string targetService);
    Task TrackMessageProcessingStarted(string correlationId);
    Task TrackMessageProcessed(string correlationId, TimeSpan processingDuration);
    Task TrackMessageFailed(string correlationId, string errorMessage, int retryCount);
    Task TrackMessageDeadLettered(string correlationId, string reason);
    Task<MessageFlowEntry?> GetMessageFlow(string correlationId);
    Task<IEnumerable<MessageFlowEntry>> GetMessageFlows(string messageType, TimeSpan? timeRange = null);
    Task<MessageFlowMetrics> GetMetrics(string messageType, string routingKey);
    Task<Dictionary<string, MessageFlowMetrics>> GetAllMetrics();
    Task CleanupOldEntries();
}

/// <summary>
/// In-memory implementation of message flow monitor
/// </summary>
public class InMemoryMessageFlowMonitor : IMessageFlowMonitor
{
    private readonly ConcurrentDictionary<string, MessageFlowEntry> _messageFlows = new();
    private readonly ConcurrentDictionary<string, MessageFlowMetrics> _aggregatedMetrics = new();
    private readonly ILogger<InMemoryMessageFlowMonitor> _logger;
    private readonly MessageFlowMonitoringConfiguration _configuration;
    private readonly Timer _cleanupTimer;
    private readonly Timer _metricsAggregationTimer;

    public InMemoryMessageFlowMonitor(
        ILogger<InMemoryMessageFlowMonitor> logger,
        IOptions<MessageFlowMonitoringConfiguration> configuration)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration.Value ?? throw new ArgumentNullException(nameof(configuration));

        // Setup cleanup timer
        _cleanupTimer = new Timer(async _ => await CleanupOldEntries(), 
            null, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(30));

        // Setup metrics aggregation timer
        _metricsAggregationTimer = new Timer(async _ => await AggregateMetrics(), 
            null, _configuration.MetricsAggregationInterval, _configuration.MetricsAggregationInterval);

        _logger.LogInformation("MessageFlowMonitor initialized with retention time: {RetentionTime}", 
            _configuration.MessageRetentionTime);
    }

    public async Task TrackMessagePublished(string correlationId, string messageType, string routingKey, string exchange, string sourceService)
    {
        if (!_configuration.EnableDetailedTracking) return;

        var entry = new MessageFlowEntry
        {
            CorrelationId = correlationId,
            MessageType = messageType,
            RoutingKey = routingKey,
            Exchange = exchange,
            SourceService = sourceService,
            PublishedAt = DateTime.UtcNow,
            Status = MessageFlowStatus.Published
        };

        _messageFlows.AddOrUpdate(correlationId, entry, (key, existing) =>
        {
            existing.PublishedAt = entry.PublishedAt;
            existing.Status = MessageFlowStatus.Published;
            return existing;
        });

        _logger.LogDebug("Tracked message published: {CorrelationId}, Type: {MessageType}, RoutingKey: {RoutingKey}",
            correlationId, messageType, routingKey);

        await Task.CompletedTask;
    }

    public async Task TrackMessageReceived(string correlationId, string targetService)
    {
        if (!_configuration.EnableDetailedTracking) return;

        if (_messageFlows.TryGetValue(correlationId, out var entry))
        {
            entry.ReceivedAt = DateTime.UtcNow;
            entry.TargetService = targetService;
            entry.Status = MessageFlowStatus.Received;

            _logger.LogDebug("Tracked message received: {CorrelationId}, Target: {TargetService}",
                correlationId, targetService);
        }

        await Task.CompletedTask;
    }

    public async Task TrackMessageProcessingStarted(string correlationId)
    {
        if (!_configuration.EnableDetailedTracking) return;

        if (_messageFlows.TryGetValue(correlationId, out var entry))
        {
            entry.Status = MessageFlowStatus.Processing;
            entry.Metadata["processing_started_at"] = DateTime.UtcNow.ToString("O");

            _logger.LogDebug("Tracked message processing started: {CorrelationId}", correlationId);
        }

        await Task.CompletedTask;
    }

    public async Task TrackMessageProcessed(string correlationId, TimeSpan processingDuration)
    {
        if (!_configuration.EnableDetailedTracking) return;

        if (_messageFlows.TryGetValue(correlationId, out var entry))
        {
            entry.ProcessedAt = DateTime.UtcNow;
            entry.ProcessingDuration = processingDuration;
            entry.Status = MessageFlowStatus.Processed;

            _logger.LogDebug("Tracked message processed: {CorrelationId}, Duration: {ProcessingDurationMs}ms",
                correlationId, processingDuration.TotalMilliseconds);
        }

        await Task.CompletedTask;
    }

    public async Task TrackMessageFailed(string correlationId, string errorMessage, int retryCount)
    {
        if (!_configuration.EnableErrorTracking) return;

        if (_messageFlows.TryGetValue(correlationId, out var entry))
        {
            entry.Status = MessageFlowStatus.Failed;
            entry.ErrorMessage = errorMessage;
            entry.RetryCount = retryCount;
            entry.Metadata["failed_at"] = DateTime.UtcNow.ToString("O");

            _logger.LogWarning("Tracked message failure: {CorrelationId}, Error: {ErrorMessage}, Retry: {RetryCount}",
                correlationId, errorMessage, retryCount);
        }

        await Task.CompletedTask;
    }

    public async Task TrackMessageDeadLettered(string correlationId, string reason)
    {
        if (!_configuration.EnableErrorTracking) return;

        if (_messageFlows.TryGetValue(correlationId, out var entry))
        {
            entry.Status = MessageFlowStatus.DeadLetter;
            entry.ErrorMessage = reason;
            entry.Metadata["dead_lettered_at"] = DateTime.UtcNow.ToString("O");

            _logger.LogError("Tracked message dead lettered: {CorrelationId}, Reason: {Reason}",
                correlationId, reason);
        }

        await Task.CompletedTask;
    }

    public async Task<MessageFlowEntry?> GetMessageFlow(string correlationId)
    {
        _messageFlows.TryGetValue(correlationId, out var entry);
        return await Task.FromResult(entry);
    }

    public async Task<IEnumerable<MessageFlowEntry>> GetMessageFlows(string messageType, TimeSpan? timeRange = null)
    {
        var cutoffTime = timeRange.HasValue ? DateTime.UtcNow.Subtract(timeRange.Value) : DateTime.MinValue;
        
        var flows = _messageFlows.Values
            .Where(entry => entry.MessageType.Equals(messageType, StringComparison.OrdinalIgnoreCase) &&
                           entry.PublishedAt >= cutoffTime)
            .OrderByDescending(entry => entry.PublishedAt)
            .ToList();

        return await Task.FromResult(flows);
    }

    public async Task<MessageFlowMetrics> GetMetrics(string messageType, string routingKey)
    {
        var key = $"{messageType}:{routingKey}";
        _aggregatedMetrics.TryGetValue(key, out var metrics);
        
        // If no cached metrics, calculate on demand
        if (metrics == null)
        {
            await CalculateMetricsForType(messageType, routingKey);
            _aggregatedMetrics.TryGetValue(key, out metrics);
        }

        return metrics ?? new MessageFlowMetrics 
        { 
            MessageType = messageType, 
            RoutingKey = routingKey,
            LastUpdated = DateTime.UtcNow
        };
    }

    public async Task<Dictionary<string, MessageFlowMetrics>> GetAllMetrics()
    {
        return await Task.FromResult(_aggregatedMetrics.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));
    }

    public async Task CleanupOldEntries()
    {
        var cutoffTime = DateTime.UtcNow.Subtract(_configuration.MessageRetentionTime);
        var keysToRemove = new List<string>();

        foreach (var kvp in _messageFlows)
        {
            if (kvp.Value.PublishedAt < cutoffTime)
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        foreach (var key in keysToRemove)
        {
            _messageFlows.TryRemove(key, out _);
        }

        if (keysToRemove.Count > 0)
        {
            _logger.LogInformation("Cleaned up {Count} old message flow entries", keysToRemove.Count);
        }

        // Also check if we exceed max tracked messages
        if (_messageFlows.Count > _configuration.MaxTrackedMessages)
        {
            var excess = _messageFlows.Count - _configuration.MaxTrackedMessages;
            var oldestEntries = _messageFlows.Values
                .OrderBy(entry => entry.PublishedAt)
                .Take(excess)
                .Select(entry => entry.CorrelationId)
                .ToList();

            foreach (var correlationId in oldestEntries)
            {
                _messageFlows.TryRemove(correlationId, out _);
            }

            _logger.LogInformation("Cleaned up {Count} excess message flow entries", excess);
        }

        await Task.CompletedTask;
    }

    private async Task AggregateMetrics()
    {
        if (!_configuration.EnablePerformanceMetrics) return;

        try
        {
            var messageTypes = _messageFlows.Values
                .Select(entry => new { entry.MessageType, entry.RoutingKey })
                .Distinct()
                .ToList();

            foreach (var messageInfo in messageTypes)
            {
                await CalculateMetricsForType(messageInfo.MessageType, messageInfo.RoutingKey);
            }

            _logger.LogDebug("Aggregated metrics for {Count} message types", messageTypes.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error aggregating message flow metrics");
        }
    }

    private async Task CalculateMetricsForType(string messageType, string routingKey)
    {
        var entries = _messageFlows.Values
            .Where(entry => entry.MessageType.Equals(messageType, StringComparison.OrdinalIgnoreCase) &&
                           entry.RoutingKey.Equals(routingKey, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (!entries.Any()) return;

        var processingTimes = entries
            .Where(entry => entry.ProcessingDuration.HasValue)
            .Select(entry => entry.ProcessingDuration!.Value.TotalMilliseconds)
            .ToList();

        var errorCounts = entries
            .Where(entry => !string.IsNullOrEmpty(entry.ErrorMessage))
            .GroupBy(entry => entry.ErrorMessage!)
            .ToDictionary(group => group.Key, group => (long)group.Count());

        var metrics = new MessageFlowMetrics
        {
            MessageType = messageType,
            RoutingKey = routingKey,
            TotalMessages = entries.Count,
            SuccessfulMessages = entries.Count(e => e.Status == MessageFlowStatus.Processed),
            FailedMessages = entries.Count(e => e.Status == MessageFlowStatus.Failed),
            DeadLetterMessages = entries.Count(e => e.Status == MessageFlowStatus.DeadLetter),
            AverageProcessingTimeMs = processingTimes.Any() ? processingTimes.Average() : 0,
            MaxProcessingTimeMs = processingTimes.Any() ? processingTimes.Max() : 0,
            MinProcessingTimeMs = processingTimes.Any() ? processingTimes.Min() : 0,
            LastUpdated = DateTime.UtcNow,
            ErrorCounts = errorCounts
        };

        metrics.SuccessRate = metrics.TotalMessages > 0 
            ? (double)metrics.SuccessfulMessages / metrics.TotalMessages * 100 
            : 0;

        var key = $"{messageType}:{routingKey}";
        _aggregatedMetrics.AddOrUpdate(key, metrics, (k, existing) => metrics);

        await Task.CompletedTask;
    }

    public void Dispose()
    {
        _cleanupTimer.Dispose();
        _metricsAggregationTimer.Dispose();
    }
}