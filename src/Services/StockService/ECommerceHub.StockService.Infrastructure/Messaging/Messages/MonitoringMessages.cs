namespace ECommerceHub.StockService.Infrastructure.Messaging.Messages;

/// <summary>
/// Base class for monitoring messages sent to gateway.monitoring exchange
/// </summary>
public abstract class MonitoringMessageBase
{
    /// <summary>
    /// Unique identifier for the message
    /// </summary>
    public Guid MessageId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Service that generated this monitoring message
    /// </summary>
    public string ServiceName { get; set; } = "StockService";

    /// <summary>
    /// Timestamp when the event occurred
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Correlation ID for tracking related operations
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Additional metadata for monitoring
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Monitoring message published when stock is successfully reserved
/// </summary>
public class StockReservedMonitoringMessage : MonitoringMessageBase
{
    /// <summary>
    /// Order identifier
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product SKU for reference
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Quantity successfully reserved
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Warehouse where stock was reserved
    /// </summary>
    public Guid WarehouseId { get; set; }

    /// <summary>
    /// Warehouse name for reference
    /// </summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>
    /// Remaining quantity after reservation
    /// </summary>
    public int RemainingQuantity { get; set; }

    /// <summary>
    /// Total value of reserved stock
    /// </summary>
    public decimal TotalValue { get; set; }

    /// <summary>
    /// Individual reservation ID
    /// </summary>
    public Guid ReservationId { get; set; }

    /// <summary>
    /// When the reservation expires
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Current stock data for monitoring
    /// </summary>
    public StockDataMonitoring StockData { get; set; } = new();
}

/// <summary>
/// Monitoring message published when stock reservation fails
/// </summary>
public class StockReservationFailedMonitoringMessage : MonitoringMessageBase
{
    /// <summary>
    /// Order identifier
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product SKU for reference
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Requested quantity that failed to reserve
    /// </summary>
    public int RequestedQuantity { get; set; }

    /// <summary>
    /// Available quantity at time of failure
    /// </summary>
    public int AvailableQuantity { get; set; }

    /// <summary>
    /// Reason for reservation failure
    /// </summary>
    public string FailureReason { get; set; } = string.Empty;

    /// <summary>
    /// Current stock data for monitoring
    /// </summary>
    public StockDataMonitoring StockData { get; set; } = new();

    /// <summary>
    /// Shortage amount (requested - available)
    /// </summary>
    public int ShortageAmount => Math.Max(0, RequestedQuantity - AvailableQuantity);
}

/// <summary>
/// Stock data for monitoring purposes
/// </summary>
public class StockDataMonitoring
{
    /// <summary>
    /// Total available quantity across all warehouses
    /// </summary>
    public int TotalAvailableQuantity { get; set; }

    /// <summary>
    /// Total reserved quantity across all warehouses
    /// </summary>
    public int TotalReservedQuantity { get; set; }

    /// <summary>
    /// Total quantity on hand across all warehouses
    /// </summary>
    public int TotalOnHandQuantity { get; set; }

    /// <summary>
    /// Low stock threshold
    /// </summary>
    public int LowStockThreshold { get; set; }

    /// <summary>
    /// Whether the product is below low stock threshold
    /// </summary>
    public bool IsLowStock => TotalAvailableQuantity <= LowStockThreshold;

    /// <summary>
    /// List of warehouse stock levels
    /// </summary>
    public List<WarehouseStockMonitoring> WarehouseStocks { get; set; } = new();
}

/// <summary>
/// Warehouse stock data for monitoring
/// </summary>
public class WarehouseStockMonitoring
{
    /// <summary>
    /// Warehouse identifier
    /// </summary>
    public Guid WarehouseId { get; set; }

    /// <summary>
    /// Warehouse name
    /// </summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>
    /// Available quantity in this warehouse
    /// </summary>
    public int AvailableQuantity { get; set; }

    /// <summary>
    /// Reserved quantity in this warehouse
    /// </summary>
    public int ReservedQuantity { get; set; }

    /// <summary>
    /// Total on-hand quantity in this warehouse
    /// </summary>
    public int OnHandQuantity { get; set; }
}