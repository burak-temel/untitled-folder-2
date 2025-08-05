using ECommerceHub.NotificationService.Domain.Entities;
using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Service for processing notification queue items
/// </summary>
public interface INotificationProcessor
{
    /// <summary>
    /// Processes a single notification from the queue
    /// </summary>
    Task<NotificationProcessingResult> ProcessNotificationAsync(NotificationQueue notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes multiple notifications in batch
    /// </summary>
    Task<BatchProcessingResult> ProcessBatchAsync(IEnumerable<NotificationQueue> notifications, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the next batch of notifications to process based on priority and scheduling
    /// </summary>
    Task<IEnumerable<NotificationQueue>> GetNextBatchAsync(int batchSize = 50, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retries a failed notification with exponential backoff
    /// </summary>
    Task<NotificationProcessingResult> RetryNotificationAsync(Guid notificationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels a scheduled notification
    /// </summary>
    Task<bool> CancelNotificationAsync(Guid notificationId, string? reason = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets processing statistics
    /// </summary>
    Task<ProcessingStatistics> GetProcessingStatisticsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Rate limiting service for notification providers
/// </summary>
public interface IRateLimitingService
{
    /// <summary>
    /// Checks if the provider can send a notification based on rate limits
    /// </summary>
    Task<bool> CanSendAsync(string provider, NotificationChannel channel, string? recipientId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a sent notification for rate limiting purposes
    /// </summary>
    Task RecordSentAsync(string provider, NotificationChannel channel, string? recipientId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets rate limit status for a provider
    /// </summary>
    Task<RateLimitStatus> GetRateLimitStatusAsync(string provider, NotificationChannel channel, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets rate limits for a provider (admin function)
    /// </summary>
    Task ResetRateLimitsAsync(string provider, NotificationChannel channel, CancellationToken cancellationToken = default);
}

/// <summary>
/// Provider selection service for choosing the best provider for a notification
/// </summary>
public interface IProviderSelector
{
    /// <summary>
    /// Selects the best available provider for a notification
    /// </summary>
    Task<string?> SelectProviderAsync(NotificationChannel channel, NotificationPriority priority, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all available providers for a channel
    /// </summary>
    Task<IEnumerable<string>> GetAvailableProvidersAsync(NotificationChannel channel, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a provider as unhealthy temporarily
    /// </summary>
    Task MarkProviderUnhealthyAsync(string provider, TimeSpan duration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets provider health status
    /// </summary>
    Task<Dictionary<string, ProviderHealthStatus>> GetProviderHealthStatusAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of notification processing
/// </summary>
public class NotificationProcessingResult
{
    public Guid NotificationId { get; set; }
    public bool IsSuccess { get; set; }
    public string? Provider { get; set; }
    public string? ExternalId { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public TimeSpan ProcessingTime { get; set; }
    public int RetryCount { get; set; }
    public DateTime ProcessedAt { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }

    public static NotificationProcessingResult Success(Guid notificationId, string provider, string? externalId = null, TimeSpan? processingTime = null, Dictionary<string, object>? metadata = null)
    {
        return new NotificationProcessingResult
        {
            NotificationId = notificationId,
            IsSuccess = true,
            Provider = provider,
            ExternalId = externalId,
            ProcessingTime = processingTime ?? TimeSpan.Zero,
            ProcessedAt = DateTime.UtcNow,
            Metadata = metadata
        };
    }

    public static NotificationProcessingResult Failure(Guid notificationId, string errorMessage, string? errorCode = null, string? provider = null, TimeSpan? processingTime = null, int retryCount = 0)
    {
        return new NotificationProcessingResult
        {
            NotificationId = notificationId,
            IsSuccess = false,
            Provider = provider,
            ErrorMessage = errorMessage,
            ErrorCode = errorCode,
            ProcessingTime = processingTime ?? TimeSpan.Zero,
            RetryCount = retryCount,
            ProcessedAt = DateTime.UtcNow
        };
    }
}

/// <summary>
/// Result of batch processing
/// </summary>
public class BatchProcessingResult
{
    public int TotalCount { get; set; }
    public int SuccessfulCount { get; set; }
    public int FailedCount { get; set; }
    public TimeSpan TotalProcessingTime { get; set; }
    public List<NotificationProcessingResult> Results { get; set; } = new();
    public Dictionary<string, int> ProviderUsage { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Processing statistics
/// </summary>
public class ProcessingStatistics
{
    public int PendingNotifications { get; set; }
    public int ProcessingNotifications { get; set; }
    public int ScheduledNotifications { get; set; }
    public int FailedNotifications { get; set; }
    public int RetriedNotifications { get; set; }
    public int TotalProcessedToday { get; set; }
    public int TotalFailedToday { get; set; }
    public double AverageProcessingTime { get; set; }
    public double SuccessRate { get; set; }
    public Dictionary<NotificationChannel, int> ProcessingByChannel { get; set; } = new();
    public Dictionary<string, int> ProcessingByProvider { get; set; } = new();
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Rate limit status for a provider
/// </summary>
public class RateLimitStatus
{
    public string Provider { get; set; } = string.Empty;
    public NotificationChannel Channel { get; set; }
    public int CurrentCount { get; set; }
    public int MaxCount { get; set; }
    public TimeSpan TimeWindow { get; set; }
    public DateTime WindowStart { get; set; }
    public DateTime? NextResetTime { get; set; }
    public bool IsLimited => CurrentCount >= MaxCount;
}

/// <summary>
/// Provider health status
/// </summary>
public class ProviderHealthStatus
{
    public string Provider { get; set; } = string.Empty;
    public NotificationChannel Channel { get; set; }
    public bool IsHealthy { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastHealthCheck { get; set; }
    public string? LastError { get; set; }
    public int Priority { get; set; }
    public double SuccessRate { get; set; }
    public TimeSpan AverageResponseTime { get; set; }
    public DateTime? TemporarilyUnavailableUntil { get; set; }
}