using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Service for managing user notification preferences
/// </summary>
public interface IUserPreferenceService
{
    /// <summary>
    /// Gets user preferences
    /// </summary>
    Task<UserPreferenceDto?> GetUserPreferencesAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates or updates user preferences
    /// </summary>
    Task<UserPreferenceDto> SaveUserPreferencesAsync(string userId, SaveUserPreferenceRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates user notification address
    /// </summary>
    Task<bool> UpdateNotificationAddressAsync(string userId, NotificationChannel channel, string address, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes user notification address
    /// </summary>
    Task<bool> RemoveNotificationAddressAsync(string userId, NotificationChannel channel, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates channel preference
    /// </summary>
    Task<bool> UpdateChannelPreferenceAsync(string userId, NotificationChannel channel, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates category preference
    /// </summary>
    Task<bool> UpdateCategoryPreferenceAsync(string userId, string category, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opts user out of all notifications
    /// </summary>
    Task<bool> OptOutUserAsync(string userId, string? reason = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opts user back in to notifications
    /// </summary>
    Task<bool> OptInUserAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets user quiet hours
    /// </summary>
    Task<bool> SetQuietHoursAsync(string userId, string? startTime, string? endTime, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets maximum notifications per day for user
    /// </summary>
    Task<bool> SetMaxNotificationsPerDayAsync(string userId, int? maxNotifications, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if user can receive notification
    /// </summary>
    Task<bool> CanUserReceiveNotificationAsync(string userId, NotificationChannel channel, string? category = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets user's notification addresses
    /// </summary>
    Task<List<NotificationAddressDto>> GetUserNotificationAddressesAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Handles unsubscribe requests
    /// </summary>
    Task<bool> HandleUnsubscribeAsync(string userId, NotificationChannel channel, string? category = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies a notification address
    /// </summary>
    Task<bool> VerifyNotificationAddressAsync(string userId, NotificationChannel channel, string verificationCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends verification for notification address
    /// </summary>
    Task<bool> SendAddressVerificationAsync(string userId, NotificationChannel channel, CancellationToken cancellationToken = default);
}