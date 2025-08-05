namespace ECommerceHub.StockService.Infrastructure.Messaging.Messages;

/// <summary>
/// Message received when an order is created
/// </summary>
public class OrderCreatedMessage
{
    /// <summary>
    /// Unique identifier of the order
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier who placed the order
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
    /// List of ordered items that need stock reservation
    /// </summary>
    public List<OrderItemMessage> Items { get; set; } = new();

    /// <summary>
    /// Total order amount
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Order status at creation
    /// </summary>
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// When the order was created
    /// </summary>
    public DateTime OrderDate { get; set; }

    /// <summary>
    /// Preferred warehouse ID for stock reservation (optional)
    /// </summary>
    public Guid? PreferredWarehouseId { get; set; }

    /// <summary>
    /// Stock reservation timeout in minutes (default: 15 minutes)
    /// </summary>
    public int ReservationTimeoutMinutes { get; set; } = 15;

    /// <summary>
    /// Correlation ID for tracking the message flow
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Source service that published this message
    /// </summary>
    public string SourceService { get; set; } = "OrderService";

    /// <summary>
    /// Timestamp when the message was published
    /// </summary>
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Order item requiring stock reservation
/// </summary>
public class OrderItemMessage
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product name
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Product SKU
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Quantity ordered
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Unit price at time of ordering
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Total price for this item (Quantity * UnitPrice)
    /// </summary>
    public decimal TotalPrice { get; set; }

    /// <summary>
    /// Order line item identifier for tracking
    /// </summary>
    public Guid? OrderLineItemId { get; set; }

    /// <summary>
    /// Preferred warehouse for this specific item (optional)
    /// </summary>
    public Guid? PreferredWarehouseId { get; set; }
}