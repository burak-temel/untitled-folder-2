namespace ECommerceHub.Shared.Domain.Events.Orders;

/// <summary>
/// Event raised when an order is cancelled
/// </summary>
public class OrderCancelledEvent : BaseDomainEvent
{
    /// <summary>
    /// Unique identifier of the cancelled order
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier who owned the order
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
    /// Reason for cancellation
    /// </summary>
    public string CancellationReason { get; set; } = string.Empty;

    /// <summary>
    /// Who initiated the cancellation (Customer, System, Admin)
    /// </summary>
    public string CancelledBy { get; set; } = string.Empty;

    /// <summary>
    /// List of items that were cancelled (for stock release)
    /// </summary>
    public List<OrderItemDto> CancelledItems { get; set; } = new();

    /// <summary>
    /// Total amount that will be refunded
    /// </summary>
    public decimal RefundAmount { get; set; }

    /// <summary>
    /// Previous order status before cancellation
    /// </summary>
    public string PreviousStatus { get; set; } = string.Empty;
}