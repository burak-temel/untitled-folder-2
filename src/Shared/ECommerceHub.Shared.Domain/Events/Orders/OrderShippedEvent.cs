namespace ECommerceHub.Shared.Domain.Events.Orders;

/// <summary>
/// Event raised when an order is shipped
/// </summary>
public class OrderShippedEvent : BaseDomainEvent
{
    /// <summary>
    /// Unique identifier of the shipped order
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
    /// Shipping tracking number
    /// </summary>
    public string TrackingNumber { get; set; } = string.Empty;

    /// <summary>
    /// Shipping carrier (FedEx, UPS, USPS, etc.)
    /// </summary>
    public string Carrier { get; set; } = string.Empty;

    /// <summary>
    /// Estimated delivery date
    /// </summary>
    public DateTime? EstimatedDeliveryDate { get; set; }

    /// <summary>
    /// Shipping address
    /// </summary>
    public AddressDto ShippingAddress { get; set; } = new();

    /// <summary>
    /// List of shipped items
    /// </summary>
    public List<OrderItemDto> ShippedItems { get; set; } = new();

    /// <summary>
    /// Shipping method used
    /// </summary>
    public string ShippingMethod { get; set; } = string.Empty;

    /// <summary>
    /// Shipping cost
    /// </summary>
    public decimal ShippingCost { get; set; }
}