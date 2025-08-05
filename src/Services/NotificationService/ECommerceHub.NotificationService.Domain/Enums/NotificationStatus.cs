namespace ECommerceHub.NotificationService.Domain.Enums;

/// <summary>
/// Status of a notification
/// </summary>
public enum NotificationStatus
{
    /// <summary>
    /// Notification is pending to be sent
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Notification is being processed
    /// </summary>
    Processing = 1,

    /// <summary>
    /// Notification has been sent successfully
    /// </summary>
    Sent = 2,

    /// <summary>
    /// Notification delivery failed
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Notification has been cancelled
    /// </summary>
    Cancelled = 4,

    /// <summary>
    /// Notification is scheduled for later delivery
    /// </summary>
    Scheduled = 5,

    /// <summary>
    /// Notification delivery was retried
    /// </summary>
    Retried = 6
}