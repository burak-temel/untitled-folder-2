namespace ECommerceHub.NotificationService.Domain.Enums;

/// <summary>
/// Available notification channels
/// </summary>
public enum NotificationChannel
{
    /// <summary>
    /// Email notification
    /// </summary>
    Email = 0,

    /// <summary>
    /// SMS notification
    /// </summary>
    SMS = 1,

    /// <summary>
    /// Push notification
    /// </summary>
    Push = 2,

    /// <summary>
    /// In-app notification
    /// </summary>
    InApp = 3,

    /// <summary>
    /// Webhook notification
    /// </summary>
    Webhook = 4
}