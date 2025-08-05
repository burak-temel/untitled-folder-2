namespace ECommerceHub.Shared.Domain.Events.Stock;

/// <summary>
/// Event raised when stock level falls below the minimum threshold
/// </summary>
public class LowStockAlertEvent : BaseDomainEvent
{
    /// <summary>
    /// Product identifier with low stock
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product name for easy identification
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Product SKU
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Current available quantity
    /// </summary>
    public int CurrentQuantity { get; set; }

    /// <summary>
    /// Minimum threshold that was breached
    /// </summary>
    public int MinimumThreshold { get; set; }

    /// <summary>
    /// Recommended reorder quantity
    /// </summary>
    public int ReorderQuantity { get; set; }

    /// <summary>
    /// Supplier information
    /// </summary>
    public string? SupplierId { get; set; }

    /// <summary>
    /// Alert priority level (Low, Medium, High, Critical)
    /// </summary>
    public string Priority { get; set; } = "Medium";

    /// <summary>
    /// Product category for grouping alerts
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Warehouse location identifier
    /// </summary>
    public string? WarehouseId { get; set; }
}