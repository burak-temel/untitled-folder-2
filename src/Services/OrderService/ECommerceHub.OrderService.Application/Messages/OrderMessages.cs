namespace ECommerceHub.OrderService.Application.Messages;

/// <summary>
/// Base class for all order-related messages
/// </summary>
public abstract class OrderMessage
{
    /// <summary>
    /// Correlation ID for tracking the message
    /// </summary>
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Timestamp when the message was created
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Order ID associated with the message
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Order number for easy reference
    /// </summary>
    public string OrderNumber { get; set; } = string.Empty;
}

/// <summary>
/// Message sent when an order is created
/// </summary>
public class OrderCreatedMessage : OrderMessage
{
    /// <summary>
    /// Customer ID who placed the order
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
    /// Total order amount
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Order items for stock reservation
    /// </summary>
    public List<OrderItemMessage> Items { get; set; } = new();

    /// <summary>
    /// Payment method used
    /// </summary>
    public string? PaymentMethod { get; set; }
}

/// <summary>
/// Message sent when an order is cancelled
/// </summary>
public class OrderCancelledMessage : OrderMessage
{
    /// <summary>
    /// Customer ID who placed the order
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Customer email for notifications
    /// </summary>
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>
    /// Cancellation reason
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Whether to process refund
    /// </summary>
    public bool ProcessRefund { get; set; }

    /// <summary>
    /// Order items to release from stock
    /// </summary>
    public List<OrderItemMessage> Items { get; set; } = new();

    /// <summary>
    /// Total amount to refund
    /// </summary>
    public decimal RefundAmount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";
}

// Gateway Monitoring Messages

/// <summary>
/// Base class for gateway monitoring events
/// </summary>
public abstract class MonitoringEventMessage
{
    /// <summary>
    /// Event timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Correlation ID for tracking
    /// </summary>
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Source service that generated the event
    /// </summary>
    public string Source { get; set; } = "OrderService";

    /// <summary>
    /// Event type identifier
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Order ID associated with the event
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Order number for easy reference
    /// </summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>
    /// Customer ID
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Additional event data
    /// </summary>
    public Dictionary<string, object> Data { get; set; } = new();
}

/// <summary>
/// Monitoring event sent when an order is created
/// </summary>
public class OrderCreatedMonitoringEvent : MonitoringEventMessage
{
    public OrderCreatedMonitoringEvent()
    {
        EventType = "OrderCreated";
    }
}

/// <summary>
/// Monitoring event sent when an order is confirmed
/// </summary>
public class OrderConfirmedMonitoringEvent : MonitoringEventMessage
{
    public OrderConfirmedMonitoringEvent()
    {
        EventType = "OrderConfirmed";
    }
}

/// <summary>
/// Monitoring event sent when an order is cancelled
/// </summary>
public class OrderCancelledMonitoringEvent : MonitoringEventMessage
{
    public OrderCancelledMonitoringEvent()
    {
        EventType = "OrderCancelled";
    }

    /// <summary>
    /// Cancellation reason
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Message sent when order status changes
/// </summary>
public class OrderStatusChangedMessage : OrderMessage
{
    /// <summary>
    /// Customer ID
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Customer email for notifications
    /// </summary>
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>
    /// Previous status
    /// </summary>
    public string PreviousStatus { get; set; } = string.Empty;

    /// <summary>
    /// New status
    /// </summary>
    public string NewStatus { get; set; } = string.Empty;

    /// <summary>
    /// Tracking number (if shipped)
    /// </summary>
    public string? TrackingNumber { get; set; }

    /// <summary>
    /// Expected delivery date (if shipped)
    /// </summary>
    public DateTime? ExpectedDeliveryDate { get; set; }
}

/// <summary>
/// Represents an order item in messages
/// </summary>
public class OrderItemMessage
{
    /// <summary>
    /// Product ID
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product name
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Product SKU
    /// </summary>
    public string? ProductSku { get; set; }

    /// <summary>
    /// Quantity ordered
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Unit price
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Total price for this item
    /// </summary>
    public decimal TotalPrice { get; set; }
}

// Stock Service Messages

/// <summary>
/// Message sent to stock service to reserve stock for an order
/// </summary>
public class ReserveStockRequest : OrderMessage
{
    /// <summary>
    /// Items to reserve
    /// </summary>
    public List<StockReservationItem> Items { get; set; } = new();

    /// <summary>
    /// Reservation expiry time
    /// </summary>
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(30);
}

/// <summary>
/// Message received from stock service confirming stock reservation
/// </summary>
public class StockReservedMessage : OrderMessage
{
    /// <summary>
    /// Reservation ID for tracking
    /// </summary>
    public string ReservationId { get; set; } = string.Empty;

    /// <summary>
    /// Reserved items
    /// </summary>
    public List<StockReservationItem> ReservedItems { get; set; } = new();

    /// <summary>
    /// Reservation expiry time
    /// </summary>
    public DateTime ExpiresAt { get; set; }
}

/// <summary>
/// Message received from stock service when stock reservation fails
/// </summary>
public class StockReservationFailedMessage : OrderMessage
{
    /// <summary>
    /// Reason for failure
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Items that could not be reserved
    /// </summary>
    public List<StockShortageItem> Shortages { get; set; } = new();
}

/// <summary>
/// Message sent to stock service to release reserved stock
/// </summary>
public class ReleaseStockRequest : OrderMessage
{
    /// <summary>
    /// Reservation ID to release
    /// </summary>
    public string ReservationId { get; set; } = string.Empty;

    /// <summary>
    /// Items to release
    /// </summary>
    public List<StockReservationItem> Items { get; set; } = new();
}

/// <summary>
/// Represents a stock reservation item
/// </summary>
public class StockReservationItem
{
    /// <summary>
    /// Product ID
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Quantity to reserve
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Warehouse ID (optional)
    /// </summary>
    public Guid? WarehouseId { get; set; }
}

/// <summary>
/// Represents a stock shortage item
/// </summary>
public class StockShortageItem
{
    /// <summary>
    /// Product ID
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Requested quantity
    /// </summary>
    public int RequestedQuantity { get; set; }

    /// <summary>
    /// Available quantity
    /// </summary>
    public int AvailableQuantity { get; set; }

    /// <summary>
    /// Shortage quantity
    /// </summary>
    public int ShortageQuantity => RequestedQuantity - AvailableQuantity;
}

// Payment Service Messages

/// <summary>
/// Message sent to payment service to process payment
/// </summary>
public class ProcessPaymentRequest : OrderMessage
{
    /// <summary>
    /// Payment amount
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Customer ID
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Payment method
    /// </summary>
    public string PaymentMethod { get; set; } = string.Empty;

    /// <summary>
    /// Payment metadata
    /// </summary>
    public Dictionary<string, string> Metadata { get; set; } = new();
}

/// <summary>
/// Message received from payment service when payment is processed successfully
/// </summary>
public class PaymentProcessedMessage : OrderMessage
{
    /// <summary>
    /// Transaction ID
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// Payment amount
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Payment method used
    /// </summary>
    public string PaymentMethod { get; set; } = string.Empty;

    /// <summary>
    /// Payment processing timestamp
    /// </summary>
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Message received from payment service when payment fails
/// </summary>
public class PaymentFailedMessage : OrderMessage
{
    /// <summary>
    /// Failure reason
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Error code
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Payment amount that failed
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";
}

// Event-Driven Stock Check Messages

/// <summary>
/// Message sent to stock service to check stock availability (event-driven)
/// </summary>
public class CheckStockAvailabilityMessage : OrderMessage
{
    /// <summary>
    /// Items to check stock for
    /// </summary>
    public List<StockCheckItem> Items { get; set; } = new();

    /// <summary>
    /// Check expires at (for caching)
    /// </summary>
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(5);
}

/// <summary>
/// Message received from stock service confirming stock availability
/// </summary>
public class StockAvailabilityConfirmedMessage : OrderMessage
{
    /// <summary>
    /// Items that are available
    /// </summary>
    public List<StockCheckResult> AvailableItems { get; set; } = new();

    /// <summary>
    /// Whether all requested items are available
    /// </summary>
    public bool AllItemsAvailable { get; set; }
}

/// <summary>
/// Message received from stock service when stock is insufficient
/// </summary>
public class StockAvailabilityFailedMessage : OrderMessage
{
    /// <summary>
    /// Reason for failure
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Items that are not available or have insufficient stock
    /// </summary>
    public List<StockShortageItem> Shortages { get; set; } = new();

    /// <summary>
    /// Items that are available (partial availability)
    /// </summary>
    public List<StockCheckResult> AvailableItems { get; set; } = new();
}

/// <summary>
/// Represents a stock check item
/// </summary>
public class StockCheckItem
{
    /// <summary>
    /// Product ID
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product SKU
    /// </summary>
    public string? ProductSku { get; set; }

    /// <summary>
    /// Requested quantity
    /// </summary>
    public int RequestedQuantity { get; set; }

    /// <summary>
    /// Warehouse ID (optional)
    /// </summary>
    public Guid? WarehouseId { get; set; }
}

/// <summary>
/// Represents a stock check result
/// </summary>
public class StockCheckResult
{
    /// <summary>
    /// Product ID
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product SKU
    /// </summary>
    public string? ProductSku { get; set; }

    /// <summary>
    /// Requested quantity
    /// </summary>
    public int RequestedQuantity { get; set; }

    /// <summary>
    /// Available quantity
    /// </summary>
    public int AvailableQuantity { get; set; }

    /// <summary>
    /// Whether the full requested quantity is available
    /// </summary>
    public bool IsAvailable => AvailableQuantity >= RequestedQuantity;

    /// <summary>
    /// Warehouse ID
    /// </summary>
    public Guid? WarehouseId { get; set; }
}