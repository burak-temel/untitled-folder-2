using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Service for tracking notification delivery
/// </summary>
public interface IDeliveryTrackingService
{
    /// <summary>
    /// Records a delivery event
    /// </summary>
    Task RecordDeliveryEventAsync(RecordDeliveryEventRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets delivery tracking for a notification
    /// </summary>
    Task<List<DeliveryTrackingDto>> GetDeliveryTrackingAsync(Guid notificationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets delivery statistics for a date range
    /// </summary>
    Task<DeliveryStatisticsDto> GetDeliveryStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null, NotificationChannel? channel = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Handles webhook delivery events from providers
    /// </summary>
    Task HandleWebhookEventAsync(string provider, string eventData, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets bounce reports
    /// </summary>
    Task<List<BounceReportDto>> GetBounceReportsAsync(DateTime? fromDate = null, DateTime? toDate = null, string? provider = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets engagement metrics
    /// </summary>
    Task<EngagementMetricsDto> GetEngagementMetricsAsync(DateTime? fromDate = null, DateTime? toDate = null, NotificationChannel? channel = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets provider performance metrics
    /// </summary>
    Task<List<ProviderPerformanceDto>> GetProviderPerformanceAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes bounce handling (marks addresses as bounced, updates user preferences)
    /// </summary>
    Task ProcessBounceHandlingAsync(Guid notificationId, string recipientAddress, string bounceType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes unsubscribe requests from delivery events
    /// </summary>
    Task ProcessUnsubscribeRequestAsync(Guid notificationId, string recipientAddress, string? category = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets delivery timeline for a notification
    /// </summary>
    Task<List<DeliveryTimelineDto>> GetDeliveryTimelineAsync(Guid notificationId, CancellationToken cancellationToken = default);
}