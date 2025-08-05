using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Monitoring;

/// <summary>
/// Message tracking information
/// </summary>
public class MessageTrackingInfo
{
    public string CorrelationId { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public string Exchange { get; set; } = string.Empty;
    public string RoutingKey { get; set; } = string.Empty;
    public DateTime PublishedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public MessageStatus Status { get; set; } = MessageStatus.Published;
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public TimeSpan? ProcessingDuration { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new();
    public string PublishedBy { get; set; } = string.Empty;
    public string? ProcessedBy { get; set; }
}

/// <summary>
/// Message status enumeration
/// </summary>
public enum MessageStatus
{
    Published,
    Processing,
    Completed,
    Failed,
    Retrying,
    DeadLettered
}

/// <summary>
/// Interface for message tracking
/// </summary>
public interface IMessageTracker
{
    /// <summary>
    /// Tracks a published message
    /// </summary>
    void TrackPublished(string correlationId, string messageType, string exchange, string routingKey, Dictionary<string, string>? metadata = null);

    /// <summary>
    /// Tracks message processing start
    /// </summary>
    void TrackProcessingStarted(string correlationId, string processedBy);

    /// <summary>
    /// Tracks message processing completion
    /// </summary>
    void TrackProcessingCompleted(string correlationId);

    /// <summary>
    /// Tracks message processing failure
    /// </summary>
    void TrackProcessingFailed(string correlationId, string errorMessage, bool willRetry = false);

    /// <summary>
    /// Tracks message sent to dead letter queue
    /// </summary>
    void TrackDeadLettered(string correlationId, string reason);

    /// <summary>
    /// Gets tracking information for a message
    /// </summary>
    MessageTrackingInfo? GetTrackingInfo(string correlationId);

    /// <summary>
    /// Gets all tracked messages matching criteria
    /// </summary>
    IEnumerable<MessageTrackingInfo> GetMessages(MessageStatus? status = null, DateTime? fromDate = null, DateTime? toDate = null);

    /// <summary>
    /// Gets message processing statistics
    /// </summary>
    MessageProcessingStatistics GetStatistics(DateTime? fromDate = null, DateTime? toDate = null);

    /// <summary>
    /// Cleans up old tracking data
    /// </summary>
    void CleanupOldData(TimeSpan maxAge);
}

/// <summary>
/// Message processing statistics
/// </summary>
public class MessageProcessingStatistics
{
    public int TotalMessages { get; set; }
    public int CompletedMessages { get; set; }
    public int FailedMessages { get; set; }
    public int RetryingMessages { get; set; }
    public int DeadLetteredMessages { get; set; }
    public double SuccessRate => TotalMessages > 0 ? (double)CompletedMessages / TotalMessages * 100 : 0;
    public TimeSpan AverageProcessingTime { get; set; }
    public TimeSpan MedianProcessingTime { get; set; }
    public TimeSpan MaxProcessingTime { get; set; }
    public Dictionary<string, int> MessageTypeDistribution { get; set; } = new();
    public Dictionary<string, int> ErrorDistribution { get; set; } = new();
}

/// <summary>
/// In-memory message tracker implementation
/// </summary>
public class InMemoryMessageTracker : IMessageTracker
{
    private readonly ConcurrentDictionary<string, MessageTrackingInfo> _trackedMessages = new();
    private readonly ILogger<InMemoryMessageTracker> _logger;
    private readonly Timer _cleanupTimer;

    public InMemoryMessageTracker(ILogger<InMemoryMessageTracker> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        // Cleanup old data every hour
        _cleanupTimer = new Timer(
            _ => CleanupOldData(TimeSpan.FromDays(1)), 
            null, 
            TimeSpan.FromHours(1), 
            TimeSpan.FromHours(1));
    }

    public void TrackPublished(string correlationId, string messageType, string exchange, string routingKey, Dictionary<string, string>? metadata = null)
    {
        var trackingInfo = new MessageTrackingInfo
        {
            CorrelationId = correlationId,
            MessageType = messageType,
            Exchange = exchange,
            RoutingKey = routingKey,
            PublishedAt = DateTime.UtcNow,
            Status = MessageStatus.Published,
            Metadata = metadata ?? new Dictionary<string, string>(),
            PublishedBy = Environment.MachineName
        };

        _trackedMessages.TryAdd(correlationId, trackingInfo);

        _logger.LogDebug("Tracked published message {MessageType} with correlation ID {CorrelationId}",
            messageType, correlationId);
    }

    public void TrackProcessingStarted(string correlationId, string processedBy)
    {
        if (_trackedMessages.TryGetValue(correlationId, out var trackingInfo))
        {
            trackingInfo.ProcessedAt = DateTime.UtcNow;
            trackingInfo.Status = MessageStatus.Processing;
            trackingInfo.ProcessedBy = processedBy;

            _logger.LogDebug("Tracked processing started for message with correlation ID {CorrelationId}",
                correlationId);
        }
        else
        {
            _logger.LogWarning("Cannot track processing start for unknown correlation ID {CorrelationId}",
                correlationId);
        }
    }

    public void TrackProcessingCompleted(string correlationId)
    {
        if (_trackedMessages.TryGetValue(correlationId, out var trackingInfo))
        {
            trackingInfo.CompletedAt = DateTime.UtcNow;
            trackingInfo.Status = MessageStatus.Completed;
            
            if (trackingInfo.ProcessedAt.HasValue)
            {
                trackingInfo.ProcessingDuration = trackingInfo.CompletedAt - trackingInfo.ProcessedAt.Value;
            }

            _logger.LogDebug("Tracked processing completed for message with correlation ID {CorrelationId}",
                correlationId);
        }
        else
        {
            _logger.LogWarning("Cannot track processing completion for unknown correlation ID {CorrelationId}",
                correlationId);
        }
    }

    public void TrackProcessingFailed(string correlationId, string errorMessage, bool willRetry = false)
    {
        if (_trackedMessages.TryGetValue(correlationId, out var trackingInfo))
        {
            trackingInfo.Status = willRetry ? MessageStatus.Retrying : MessageStatus.Failed;
            trackingInfo.ErrorMessage = errorMessage;
            trackingInfo.RetryCount += willRetry ? 1 : 0;

            _logger.LogDebug("Tracked processing failure for message with correlation ID {CorrelationId}, will retry: {WillRetry}",
                correlationId, willRetry);
        }
        else
        {
            _logger.LogWarning("Cannot track processing failure for unknown correlation ID {CorrelationId}",
                correlationId);
        }
    }

    public void TrackDeadLettered(string correlationId, string reason)
    {
        if (_trackedMessages.TryGetValue(correlationId, out var trackingInfo))
        {
            trackingInfo.Status = MessageStatus.DeadLettered;
            trackingInfo.ErrorMessage = reason;
            trackingInfo.CompletedAt = DateTime.UtcNow;

            _logger.LogDebug("Tracked dead lettered message with correlation ID {CorrelationId}, reason: {Reason}",
                correlationId, reason);
        }
        else
        {
            _logger.LogWarning("Cannot track dead lettering for unknown correlation ID {CorrelationId}",
                correlationId);
        }
    }

    public MessageTrackingInfo? GetTrackingInfo(string correlationId)
    {
        return _trackedMessages.TryGetValue(correlationId, out var trackingInfo) ? trackingInfo : null;
    }

    public IEnumerable<MessageTrackingInfo> GetMessages(MessageStatus? status = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _trackedMessages.Values.AsEnumerable();

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(m => m.PublishedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(m => m.PublishedAt <= toDate.Value);
        }

        return query.OrderByDescending(m => m.PublishedAt);
    }

    public MessageProcessingStatistics GetStatistics(DateTime? fromDate = null, DateTime? toDate = null)
    {
        var messages = GetMessages(fromDate: fromDate, toDate: toDate).ToList();

        var completedMessages = messages.Where(m => m.ProcessingDuration.HasValue).ToList();
        var processingTimes = completedMessages.Select(m => m.ProcessingDuration!.Value).ToList();

        var statistics = new MessageProcessingStatistics
        {
            TotalMessages = messages.Count,
            CompletedMessages = messages.Count(m => m.Status == MessageStatus.Completed),
            FailedMessages = messages.Count(m => m.Status == MessageStatus.Failed),
            RetryingMessages = messages.Count(m => m.Status == MessageStatus.Retrying),
            DeadLetteredMessages = messages.Count(m => m.Status == MessageStatus.DeadLettered),
            MessageTypeDistribution = messages.GroupBy(m => m.MessageType)
                .ToDictionary(g => g.Key, g => g.Count()),
            ErrorDistribution = messages.Where(m => !string.IsNullOrEmpty(m.ErrorMessage))
                .GroupBy(m => m.ErrorMessage!)
                .ToDictionary(g => g.Key, g => g.Count())
        };

        if (processingTimes.Any())
        {
            statistics.AverageProcessingTime = TimeSpan.FromTicks((long)processingTimes.Average(t => t.Ticks));
            statistics.MedianProcessingTime = processingTimes.OrderBy(t => t).Skip(processingTimes.Count / 2).First();
            statistics.MaxProcessingTime = processingTimes.Max();
        }

        return statistics;
    }

    public void CleanupOldData(TimeSpan maxAge)
    {
        var cutoffTime = DateTime.UtcNow - maxAge;
        var keysToRemove = _trackedMessages.Where(kvp => kvp.Value.PublishedAt < cutoffTime)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in keysToRemove)
        {
            _trackedMessages.TryRemove(key, out _);
        }

        if (keysToRemove.Count > 0)
        {
            _logger.LogInformation("Cleaned up {Count} old message tracking records", keysToRemove.Count);
        }
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
    }
}