namespace ECommerceHub.NotificationService.Domain.Enums;

/// <summary>
/// Delivery status for notifications
/// </summary>
public enum DeliveryStatus
{
    /// <summary>
    /// Notification was delivered successfully
    /// </summary>
    Delivered = 0,

    /// <summary>
    /// Notification bounced back
    /// </summary>
    Bounced = 1,

    /// <summary>
    /// Notification was opened by recipient
    /// </summary>
    Opened = 2,

    /// <summary>
    /// Link in notification was clicked
    /// </summary>
    Clicked = 3,

    /// <summary>
    /// Recipient complained about the notification
    /// </summary>
    Complained = 4,

    /// <summary>
    /// Recipient unsubscribed
    /// </summary>
    Unsubscribed = 5,

    /// <summary>
    /// Delivery failed temporarily
    /// </summary>
    TemporaryFailure = 6,

    /// <summary>
    /// Delivery failed permanently
    /// </summary>
    PermanentFailure = 7
}