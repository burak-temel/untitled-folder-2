namespace ECommerceHub.Shared.Domain.Events.Orders;

/// <summary>
/// Event raised when an order status changes
/// </summary>
public class OrderStatusChangedEvent : BaseDomainEvent
{
    /// <summary>
    /// Unique identifier of the order
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier who owns the order
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Customer email for notifications
    /// </summary>
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>
    /// Customer name for notifications
    /// </summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// Previous order status
    /// </summary>
    public string PreviousStatus { get; set; } = string.Empty;

    /// <summary>
    /// New order status
    /// </summary>
    public string NewStatus { get; set; } = string.Empty;

    /// <summary>
    /// Reason for status change (optional)
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Additional status-specific data
    /// </summary>
    public Dictionary<string, object> StatusData { get; set; } = new();

    /// <summary>
    /// Total order amount
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// List of order items
    /// </summary>
    public List<OrderItemDto> Items { get; set; } = new();

    /// <summary>
    /// Tracking number (if applicable for shipping status)
    /// </summary>
    public string? TrackingNumber { get; set; }

    /// <summary>
    /// Estimated delivery date (if applicable)
    /// </summary>
    public DateTime? EstimatedDeliveryDate { get; set; }

    /// <summary>
    /// Whether this status change requires customer notification
    /// </summary>
    public bool RequiresNotification { get; set; } = true;

    /// <summary>
    /// Priority level for the notification
    /// </summary>
    public string NotificationPriority { get; set; } = "Medium";

    /// <summary>
    /// User ID who triggered the status change (if manual)
    /// </summary>
    public Guid? ChangedByUserId { get; set; }

    /// <summary>
    /// System component that triggered the status change
    /// </summary>
    public string? ChangedBySystem { get; set; }
}