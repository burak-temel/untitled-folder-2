namespace ECommerceHub.NotificationService.Domain.Enums;

/// <summary>
/// Priority levels for notifications
/// </summary>
public enum NotificationPriority
{
    /// <summary>
    /// Low priority - can be delayed
    /// </summary>
    Low = 0,

    /// <summary>
    /// Normal priority - standard delivery
    /// </summary>
    Normal = 1,

    /// <summary>
    /// Medium priority - moderate urgency
    /// </summary>
    Medium = 2,

    /// <summary>
    /// High priority - expedited delivery
    /// </summary>
    High = 3,

    /// <summary>
    /// Critical priority - immediate delivery
    /// </summary>
    Critical = 4
}