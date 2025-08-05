namespace ECommerceHub.StockService.Domain.Enums;

/// <summary>
/// Types of stock movements
/// </summary>
public enum StockMovementType
{
    /// <summary>
    /// Initial stock setup
    /// </summary>
    Initial = 0,

    /// <summary>
    /// Stock received from supplier
    /// </summary>
    Received = 1,

    /// <summary>
    /// Stock sold to customer
    /// </summary>
    Sold = 2,

    /// <summary>
    /// Stock reserved for order
    /// </summary>
    Reserved = 3,

    /// <summary>
    /// Stock reservation released
    /// </summary>
    ReservationReleased = 4,

    /// <summary>
    /// Stock adjusted (manual correction)
    /// </summary>
    Adjustment = 5,

    /// <summary>
    /// Stock damaged or lost
    /// </summary>
    Damaged = 6,

    /// <summary>
    /// Stock returned by customer
    /// </summary>
    Returned = 7,

    /// <summary>
    /// Stock transferred to another warehouse
    /// </summary>
    TransferOut = 8,

    /// <summary>
    /// Stock received from another warehouse
    /// </summary>
    TransferIn = 9,

    /// <summary>
    /// Stock expired
    /// </summary>
    Expired = 10
}