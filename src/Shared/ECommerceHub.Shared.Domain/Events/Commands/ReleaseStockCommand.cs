namespace ECommerceHub.Shared.Domain.Events.Commands;

/// <summary>
/// Command to release previously reserved stock
/// </summary>
public class ReleaseStockCommand : BaseCommand
{
    /// <summary>
    /// Order identifier that had the stock reservation
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier for audit purposes
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// List of items to release from reservation
    /// </summary>
    public List<StockReleaseItem> Items { get; set; } = new();

    /// <summary>
    /// Reason for releasing stock (OrderCancelled, OrderExpired, etc.)
    /// </summary>
    public string ReleaseReason { get; set; } = string.Empty;

    /// <summary>
    /// Original reservation identifier to track
    /// </summary>
    public Guid? ReservationId { get; set; }
}

/// <summary>
/// Stock release item details
/// </summary>
public class StockReleaseItem
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product SKU for easier identification
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Quantity to release
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Warehouse location where stock was reserved
    /// </summary>
    public string? WarehouseId { get; set; }
}