using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Service for managing notifications
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Sends a notification immediately
    /// </summary>
    Task<NotificationResponseDto> SendNotificationAsync(SendNotificationRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Schedules a notification for future delivery
    /// </summary>
    Task<NotificationResponseDto> ScheduleNotificationAsync(ScheduleNotificationRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends multiple notifications in bulk
    /// </summary>
    Task<BulkNotificationResponseDto> SendBulkNotificationsAsync(BulkNotificationRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets notification status by ID
    /// </summary>
    Task<NotificationStatusDto?> GetNotificationStatusAsync(Guid notificationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets notification history for a user
    /// </summary>
    Task<List<NotificationHistoryDto>> GetNotificationHistoryAsync(string userId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels a scheduled notification
    /// </summary>
    Task<bool> CancelNotificationAsync(Guid notificationId, string? reason = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retries a failed notification
    /// </summary>
    Task<NotificationResponseDto> RetryNotificationAsync(Guid notificationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets notification statistics
    /// </summary>
    Task<NotificationStatisticsDto> GetNotificationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets delivery analytics
    /// </summary>
    Task<List<DeliveryAnalyticsDto>> GetDeliveryAnalyticsAsync(NotificationChannel? channel = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);
}