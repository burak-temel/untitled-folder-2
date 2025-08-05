namespace ECommerceHub.Shared.Domain.Events.Stock;

/// <summary>
/// Event raised when stock reservation fails
/// </summary>
public class StockReservationFailedEvent : BaseDomainEvent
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
    /// Reason for reservation failure
    /// </summary>
    public string FailureReason { get; set; } = string.Empty;

    /// <summary>
    /// List of items that failed to reserve
    /// </summary>
    public List<FailedReservationItem> FailedItems { get; set; } = new();

    /// <summary>
    /// List of items that were partially reserved (if any)
    /// </summary>
    public List<ReservedStockItem> PartiallyReservedItems { get; set; } = new();

    /// <summary>
    /// Error code for categorizing failure type
    /// </summary>
    public string ErrorCode { get; set; } = string.Empty;

    /// <summary>
    /// Suggested actions for resolving the issue
    /// </summary>
    public List<string> SuggestedActions { get; set; } = new();
}

/// <summary>
/// Details of a failed stock reservation item
/// </summary>
public class FailedReservationItem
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
    /// Available quantity at time of request
    /// </summary>
    public int AvailableQuantity { get; set; }

    /// <summary>
    /// Specific reason for this item's failure
    /// </summary>
    public string FailureReason { get; set; } = string.Empty;

    /// <summary>
    /// Expected restock date if known
    /// </summary>
    public DateTime? ExpectedRestockDate { get; set; }

    /// <summary>
    /// Alternative products that could be substituted
    /// </summary>
    public List<Guid> AlternativeProductIds { get; set; } = new();
}