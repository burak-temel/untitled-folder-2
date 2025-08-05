namespace ECommerceHub.StockService.Infrastructure.Messaging.Messages;

/// <summary>
/// Message published when stock has been successfully reserved for an order
/// </summary>
public class StockReservedMessage
{
    /// <summary>
    /// Order identifier that requested the reservation
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier for audit purposes
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Unique reservation identifier
    /// </summary>
    public Guid ReservationId { get; set; }

    /// <summary>
    /// List of successfully reserved items
    /// </summary>
    public List<ReservedStockItemMessage> ReservedItems { get; set; } = new();

    /// <summary>
    /// When the reservation expires
    /// </summary>
    public DateTime ReservationExpiresAt { get; set; }

    /// <summary>
    /// Total value of reserved stock
    /// </summary>
    public decimal TotalReservedValue { get; set; }

    /// <summary>
    /// Warehouse locations involved in the reservation
    /// </summary>
    public List<Guid> WarehouseIds { get; set; } = new();

    /// <summary>
    /// Status of the reservation
    /// </summary>
    public string Status { get; set; } = "Reserved";

    /// <summary>
    /// When the reservation was created
    /// </summary>
    public DateTime ReservedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Correlation ID for tracking the message flow
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Source service that published this message
    /// </summary>
    public string SourceService { get; set; } = "StockService";

    /// <summary>
    /// Timestamp when the message was published
    /// </summary>
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Details of a successfully reserved stock item
/// </summary>
public class ReservedStockItemMessage
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product SKU
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Product name
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Quantity successfully reserved
    /// </summary>
    public int ReservedQuantity { get; set; }

    /// <summary>
    /// Unit price at time of reservation
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Total value of this reserved item
    /// </summary>
    public decimal TotalValue { get; set; }

    /// <summary>
    /// Warehouse location where stock was reserved
    /// </summary>
    public Guid WarehouseId { get; set; }

    /// <summary>
    /// Warehouse name for reference
    /// </summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>
    /// Remaining available quantity after reservation
    /// </summary>
    public int RemainingQuantity { get; set; }

    /// <summary>
    /// Order line item identifier for tracking
    /// </summary>
    public Guid? OrderLineItemId { get; set; }

    /// <summary>
    /// Individual reservation ID for this item
    /// </summary>
    public Guid ItemReservationId { get; set; }
}

/// <summary>
/// Message published when stock reservation fails
/// </summary>
public class StockReservationFailedMessage
{
    /// <summary>
    /// Order identifier that requested the reservation
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier for audit purposes
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Reason for the reservation failure
    /// </summary>
    public string FailureReason { get; set; } = string.Empty;

    /// <summary>
    /// List of items that could not be reserved
    /// </summary>
    public List<FailedReservationItemMessage> FailedItems { get; set; } = new();

    /// <summary>
    /// List of items that were successfully reserved before failure (need to be released)
    /// </summary>
    public List<ReservedStockItemMessage> PartiallyReservedItems { get; set; } = new();

    /// <summary>
    /// When the reservation failure occurred
    /// </summary>
    public DateTime FailedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Correlation ID for tracking the message flow
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Source service that published this message
    /// </summary>
    public string SourceService { get; set; } = "StockService";

    /// <summary>
    /// Timestamp when the message was published
    /// </summary>
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Details of a failed stock reservation item
/// </summary>
public class FailedReservationItemMessage
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product SKU
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Product name
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Requested quantity
    /// </summary>
    public int RequestedQuantity { get; set; }

    /// <summary>
    /// Available quantity at time of reservation attempt
    /// </summary>
    public int AvailableQuantity { get; set; }

    /// <summary>
    /// Specific reason why this item failed to reserve
    /// </summary>
    public string FailureReason { get; set; } = string.Empty;

    /// <summary>
    /// Order line item identifier for tracking
    /// </summary>
    public Guid? OrderLineItemId { get; set; }
}