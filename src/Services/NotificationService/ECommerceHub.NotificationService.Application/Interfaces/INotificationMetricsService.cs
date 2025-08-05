using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Service for recording business metrics related to notification operations
/// </summary>
public interface INotificationMetricsService
{
    /// <summary>
    /// Records when a notification is sent
    /// </summary>
    void RecordNotificationSent(NotificationChannel channel, bool successful, string? providerType = null);
    
    /// <summary>
    /// Records notification delivery status
    /// </summary>
    void RecordNotificationDelivery(NotificationChannel channel, bool delivered, string? failureReason = null);
    
    /// <summary>
    /// Records notification processing time
    /// </summary>
    void RecordProcessingTime(string operation, TimeSpan duration);
    
    /// <summary>
    /// Records notification template usage
    /// </summary>
    void RecordTemplateUsage(string templateType, bool successful);
    
    /// <summary>
    /// Records notification queue depth
    /// </summary>
    void UpdateQueueDepth(int depth);
    
    /// <summary>
    /// Records provider-specific errors
    /// </summary>
    void RecordProviderError(string providerType, string errorType);
    
    /// <summary>
    /// Records user preference updates
    /// </summary>
    void RecordUserPreferenceUpdate(NotificationChannel channel, bool enabled);
    
    /// <summary>
    /// Records notification retry attempts
    /// </summary>
    void RecordRetryAttempt(NotificationChannel channel, int attemptNumber);
}