namespace ECommerceHub.NotificationService.Domain.Enums;

/// <summary>
/// Types of notification templates
/// </summary>
public enum NotificationTemplateType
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
    /// Push notification for mobile apps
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