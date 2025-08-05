namespace ECommerceHub.Shared.Domain.Events.Commands;

/// <summary>
/// Command to reserve stock for an order
/// </summary>
public class ReserveStockCommand : BaseCommand
{
    /// <summary>
    /// Order identifier requesting the stock reservation
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier for audit purposes
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// List of items to reserve
    /// </summary>
    public List<StockReservationItem> Items { get; set; } = new();

    /// <summary>
    /// Reservation expiry time (how long to hold the stock)
    /// </summary>
    public DateTime ReservationExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(15);

    /// <summary>
    /// Priority of the reservation (Normal, High, Critical)
    /// </summary>
    public string Priority { get; set; } = "Normal";
}

/// <summary>
/// Stock reservation item details
/// </summary>
public class StockReservationItem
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
    /// Quantity to reserve
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Preferred warehouse location (optional)
    /// </summary>
    public string? PreferredWarehouseId { get; set; }
}