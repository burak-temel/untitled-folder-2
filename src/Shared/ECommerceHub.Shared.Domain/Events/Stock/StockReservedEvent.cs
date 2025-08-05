namespace ECommerceHub.Shared.Domain.Events.Stock;

/// <summary>
/// Event raised when stock has been successfully reserved
/// </summary>
public class StockReservedEvent : BaseDomainEvent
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
    public List<ReservedStockItem> ReservedItems { get; set; } = new();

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
    public List<string> WarehouseIds { get; set; } = new();
}

/// <summary>
/// Details of a successfully reserved stock item
/// </summary>
public class ReservedStockItem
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
    /// Warehouse location where stock was reserved
    /// </summary>
    public string WarehouseId { get; set; } = string.Empty;

    /// <summary>
    /// Remaining available quantity after reservation
    /// </summary>
    public int RemainingQuantity { get; set; }
}