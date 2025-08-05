using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using Prometheus;

namespace ECommerceHub.NotificationService.Application.Services;

/// <summary>
/// Service for recording business metrics related to notification operations using Prometheus
/// </summary>
public class NotificationMetricsService : INotificationMetricsService
{
    // Notification sending metrics
    private static readonly Counter NotificationsSentTotal = Metrics
        .CreateCounter("notifications_sent_total", "Total number of notifications sent", 
            new[] { "channel", "success", "provider" });
    
    // Delivery metrics
    private static readonly Counter NotificationDeliveriesTotal = Metrics
        .CreateCounter("notification_deliveries_total", "Total number of notification deliveries", 
            new[] { "channel", "delivered", "failure_reason" });
    
    // Processing time metrics
    private static readonly Histogram NotificationProcessingDuration = Metrics
        .CreateHistogram("notification_processing_duration_seconds", "Time spent processing notifications", 
            new[] { "operation" });
    
    // Template usage metrics
    private static readonly Counter TemplateUsageTotal = Metrics
        .CreateCounter("notification_template_usage_total", "Total template usage count", 
            new[] { "template_type", "success" });
    
    // Queue metrics
    private static readonly Gauge NotificationQueueDepth = Metrics
        .CreateGauge("notification_queue_depth", "Current depth of notification queue");
    
    // Provider error metrics
    private static readonly Counter ProviderErrorsTotal = Metrics
        .CreateCounter("notification_provider_errors_total", "Total provider errors", 
            new[] { "provider_type", "error_type" });
    
    // User preference metrics
    private static readonly Counter UserPreferenceUpdatesTotal = Metrics
        .CreateCounter("user_preference_updates_total", "Total user preference updates", 
            new[] { "channel", "enabled" });
    
    // Retry metrics
    private static readonly Counter NotificationRetriesTotal = Metrics
        .CreateCounter("notification_retries_total", "Total notification retry attempts", 
            new[] { "channel" });
    
    private static readonly Histogram NotificationRetryAttemptHistogram = Metrics
        .CreateHistogram("notification_retry_attempt_number", "Distribution of retry attempt numbers", 
            new[] { "channel" });
    
    // Channel-specific metrics
    private static readonly Counter EmailNotificationsTotal = Metrics
        .CreateCounter("email_notifications_total", "Total email notifications", new[] { "success" });
    
    private static readonly Counter SmsNotificationsTotal = Metrics
        .CreateCounter("sms_notifications_total", "Total SMS notifications", new[] { "success" });
    
    private static readonly Counter PushNotificationsTotal = Metrics
        .CreateCounter("push_notifications_total", "Total push notifications", new[] { "success" });

    public void RecordNotificationSent(NotificationChannel channel, bool successful, string? providerType = null)
    {
        var provider = providerType ?? "unknown";
        NotificationsSentTotal.WithLabels(channel.ToString().ToLower(), successful.ToString().ToLower(), provider).Inc();
        
        // Also record channel-specific metrics
        switch (channel)
        {
            case NotificationChannel.Email:
                EmailNotificationsTotal.WithLabels(successful.ToString().ToLower()).Inc();
                break;
            case NotificationChannel.SMS:
                SmsNotificationsTotal.WithLabels(successful.ToString().ToLower()).Inc();
                break;
            case NotificationChannel.Push:
                PushNotificationsTotal.WithLabels(successful.ToString().ToLower()).Inc();
                break;
        }
    }

    public void RecordNotificationDelivery(NotificationChannel channel, bool delivered, string? failureReason = null)
    {
        var reason = delivered ? "success" : (failureReason ?? "unknown");
        NotificationDeliveriesTotal.WithLabels(channel.ToString().ToLower(), delivered.ToString().ToLower(), reason).Inc();
    }

    public void RecordProcessingTime(string operation, TimeSpan duration)
    {
        NotificationProcessingDuration.WithLabels(operation).Observe(duration.TotalSeconds);
    }

    public void RecordTemplateUsage(string templateType, bool successful)
    {
        TemplateUsageTotal.WithLabels(SanitizeLabel(templateType), successful.ToString().ToLower()).Inc();
    }

    public void UpdateQueueDepth(int depth)
    {
        NotificationQueueDepth.Set(depth);
    }

    public void RecordProviderError(string providerType, string errorType)
    {
        ProviderErrorsTotal.WithLabels(SanitizeLabel(providerType), SanitizeLabel(errorType)).Inc();
    }

    public void RecordUserPreferenceUpdate(NotificationChannel channel, bool enabled)
    {
        UserPreferenceUpdatesTotal.WithLabels(channel.ToString().ToLower(), enabled.ToString().ToLower()).Inc();
    }

    public void RecordRetryAttempt(NotificationChannel channel, int attemptNumber)
    {
        var channelLabel = channel.ToString().ToLower();
        NotificationRetriesTotal.WithLabels(channelLabel).Inc();
        NotificationRetryAttemptHistogram.WithLabels(channelLabel).Observe(attemptNumber);
    }
    
    private static string SanitizeLabel(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return "unknown";
            
        // Convert to lowercase and limit length for better metric labels
        var sanitized = input.ToLowerInvariant().Trim();
        if (sanitized.Length > 50)
            sanitized = sanitized[..50];
            
        // Replace spaces and special characters with underscores
        return System.Text.RegularExpressions.Regex.Replace(sanitized, @"[^a-z0-9]", "_");
    }
}