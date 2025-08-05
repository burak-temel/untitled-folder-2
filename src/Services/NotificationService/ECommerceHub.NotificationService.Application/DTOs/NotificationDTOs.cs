using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.DTOs;

/// <summary>
/// Request to send a notification
/// </summary>
public class SendNotificationRequestDto
{
    public string? CorrelationId { get; set; }
    public NotificationChannel Channel { get; set; }
    public NotificationPriority Priority { get; set; } = NotificationPriority.Medium;
    public List<string> Recipients { get; set; } = new();
    public string TemplateId { get; set; } = string.Empty;
    public object? TemplateData { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string? Body { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
    public string? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
}

/// <summary>
/// Request to schedule a notification
/// </summary>
public class ScheduleNotificationRequestDto
{
    public string RecipientId { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public Guid TemplateId { get; set; }
    public Dictionary<string, string> Parameters { get; set; } = new();
    public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
    public DateTime ScheduledAt { get; set; }
    public string? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

/// <summary>
/// Request to send bulk notifications
/// </summary>
public class BulkNotificationRequestDto
{
    public List<BulkNotificationItemDto> Notifications { get; set; } = new();
    public Guid TemplateId { get; set; }
    public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
    public string? ReferenceType { get; set; }
    public Dictionary<string, string>? GlobalMetadata { get; set; }
}

/// <summary>
/// Individual notification item in bulk request
/// </summary>
public class BulkNotificationItemDto
{
    public string RecipientId { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public Dictionary<string, string> Parameters { get; set; } = new();
    public string? ReferenceId { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

/// <summary>
/// Response after sending notification
/// </summary>
public class NotificationResponseDto
{
    public Guid NotificationId { get; set; }
    public NotificationStatus Status { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
}

/// <summary>
/// Response for bulk notifications
/// </summary>
public class BulkNotificationResponseDto
{
    public List<NotificationResponseDto> Notifications { get; set; } = new();
    public int TotalCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Notification status information
/// </summary>
public class NotificationStatusDto
{
    public Guid Id { get; set; }
    public string RecipientId { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public Guid TemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public NotificationStatus Status { get; set; }
    public NotificationPriority Priority { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetryAttempts { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public string? LastErrorMessage { get; set; }
    public string? Provider { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

/// <summary>
/// Notification history item
/// </summary>
public class NotificationHistoryDto
{
    public Guid Id { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public NotificationTemplateType TemplateType { get; set; }
    public NotificationStatus Status { get; set; }
    public NotificationPriority Priority { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string? Provider { get; set; }
    public string? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
    public string Subject { get; set; } = string.Empty;
}

/// <summary>
/// Notification statistics
/// </summary>
public class NotificationStatisticsDto
{
    public int TotalNotifications { get; set; }
    public int PendingNotifications { get; set; }
    public int ProcessingNotifications { get; set; }
    public int SentNotifications { get; set; }
    public int FailedNotifications { get; set; }
    public int CancelledNotifications { get; set; }
    public int ScheduledNotifications { get; set; }
    public Dictionary<NotificationChannel, int> NotificationsByChannel { get; set; } = new();
    public Dictionary<NotificationPriority, int> NotificationsByPriority { get; set; } = new();
    public double AverageDeliveryTime { get; set; }
    public double SuccessRate { get; set; }
}

/// <summary>
/// Delivery analytics data
/// </summary>
public class DeliveryAnalyticsDto
{
    public DateTime Date { get; set; }
    public NotificationChannel? Channel { get; set; }
    public int TotalSent { get; set; }
    public int Delivered { get; set; }
    public int Bounced { get; set; }
    public int Opened { get; set; }
    public int Clicked { get; set; }
    public int Complained { get; set; }
    public int Unsubscribed { get; set; }
    public double DeliveryRate { get; set; }
    public double OpenRate { get; set; }
    public double ClickRate { get; set; }
    public double BounceRate { get; set; }
}