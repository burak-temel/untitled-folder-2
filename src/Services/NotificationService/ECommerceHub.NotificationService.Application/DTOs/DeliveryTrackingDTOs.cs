using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.DTOs;

/// <summary>
/// Request to record a delivery event
/// </summary>
public class RecordDeliveryEventRequestDto
{
    public Guid NotificationId { get; set; }
    public DeliveryStatus Status { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;
    public string? ProviderMessageId { get; set; }
    public DateTime? EventTimestamp { get; set; }
    public string? EventData { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
    public string? Location { get; set; }
    public string? DeviceInfo { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public string? BounceCategory { get; set; }
    public string? BounceSubcategory { get; set; }
}

/// <summary>
/// Delivery tracking information
/// </summary>
public class DeliveryTrackingDto
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public DeliveryStatus Status { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string? ProviderMessageId { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public DateTime EventTimestamp { get; set; }
    public string? EventData { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
    public string? Location { get; set; }
    public string? DeviceInfo { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public string? BounceCategory { get; set; }
    public string? BounceSubcategory { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Delivery statistics
/// </summary>
public class DeliveryStatisticsDto
{
    public int TotalDeliveries { get; set; }
    public int Delivered { get; set; }
    public int Bounced { get; set; }
    public int Opened { get; set; }
    public int Clicked { get; set; }
    public int Complained { get; set; }
    public int Unsubscribed { get; set; }
    public int TemporaryFailures { get; set; }
    public int PermanentFailures { get; set; }
    public double DeliveryRate { get; set; }
    public double OpenRate { get; set; }
    public double ClickRate { get; set; }
    public double BounceRate { get; set; }
    public double ComplaintRate { get; set; }
    public double UnsubscribeRate { get; set; }
    public Dictionary<NotificationChannel, DeliveryChannelStatsDto> ChannelStats { get; set; } = new();
    public Dictionary<string, DeliveryProviderStatsDto> ProviderStats { get; set; } = new();
}

/// <summary>
/// Delivery statistics by channel
/// </summary>
public class DeliveryChannelStatsDto
{
    public NotificationChannel Channel { get; set; }
    public int TotalDeliveries { get; set; }
    public int Delivered { get; set; }
    public int Failed { get; set; }
    public double DeliveryRate { get; set; }
    public double AverageDeliveryTime { get; set; }
}

/// <summary>
/// Delivery statistics by provider
/// </summary>
public class DeliveryProviderStatsDto
{
    public string Provider { get; set; } = string.Empty;
    public int TotalDeliveries { get; set; }
    public int Successful { get; set; }
    public int Failed { get; set; }
    public double SuccessRate { get; set; }
    public double AverageResponseTime { get; set; }
}

/// <summary>
/// Bounce report
/// </summary>
public class BounceReportDto
{
    public Guid NotificationId { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public DateTime BounceTimestamp { get; set; }
    public string? BounceCategory { get; set; }
    public string? BounceSubcategory { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public NotificationChannel Channel { get; set; }
    public string TemplateName { get; set; } = string.Empty;
}

/// <summary>
/// Engagement metrics
/// </summary>
public class EngagementMetricsDto
{
    public int TotalNotifications { get; set; }
    public int TotalOpens { get; set; }
    public int TotalClicks { get; set; }
    public int UniqueOpens { get; set; }
    public int UniqueClicks { get; set; }
    public double OpenRate { get; set; }
    public double ClickRate { get; set; }
    public double ClickToOpenRate { get; set; }
    public Dictionary<NotificationChannel, EngagementChannelStatsDto> ChannelEngagement { get; set; } = new();
    public List<TopEngagementTemplateDto> TopTemplates { get; set; } = new();
    public List<EngagementTimelineDto> Timeline { get; set; } = new();
}

/// <summary>
/// Engagement statistics by channel
/// </summary>
public class EngagementChannelStatsDto
{
    public NotificationChannel Channel { get; set; }
    public int Opens { get; set; }
    public int Clicks { get; set; }
    public double OpenRate { get; set; }
    public double ClickRate { get; set; }
}

/// <summary>
/// Top performing template by engagement
/// </summary>
public class TopEngagementTemplateDto
{
    public Guid TemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public int Opens { get; set; }
    public int Clicks { get; set; }
    public double OpenRate { get; set; }
    public double ClickRate { get; set; }
}

/// <summary>
/// Engagement timeline data
/// </summary>
public class EngagementTimelineDto
{
    public DateTime Date { get; set; }
    public int Opens { get; set; }
    public int Clicks { get; set; }
    public double OpenRate { get; set; }
    public double ClickRate { get; set; }
}

/// <summary>
/// Provider performance metrics
/// </summary>
public class ProviderPerformanceDto
{
    public string Provider { get; set; } = string.Empty;
    public NotificationChannel Channel { get; set; }
    public int TotalNotifications { get; set; }
    public int Successful { get; set; }
    public int Failed { get; set; }
    public double SuccessRate { get; set; }
    public double AverageResponseTime { get; set; }
    public double AverageRetryCount { get; set; }
    public DateTime? LastFailure { get; set; }
    public string? LastFailureReason { get; set; }
    public bool IsHealthy { get; set; }
    public List<ProviderPerformanceTimelineDto> Timeline { get; set; } = new();
}

/// <summary>
/// Provider performance timeline
/// </summary>
public class ProviderPerformanceTimelineDto
{
    public DateTime Date { get; set; }
    public int TotalNotifications { get; set; }
    public int Successful { get; set; }
    public int Failed { get; set; }
    public double SuccessRate { get; set; }
    public double AverageResponseTime { get; set; }
}

/// <summary>
/// Delivery timeline entry
/// </summary>
public class DeliveryTimelineDto
{
    public DateTime Timestamp { get; set; }
    public DeliveryStatus Status { get; set; }
    public string? Provider { get; set; }
    public string? Message { get; set; }
    public string? Details { get; set; }
    public long? DurationMs { get; set; }
}