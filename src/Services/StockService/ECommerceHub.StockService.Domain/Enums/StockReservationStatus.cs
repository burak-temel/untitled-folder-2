namespace ECommerceHub.StockService.Domain.Enums;

/// <summary>
/// Status of a stock reservation
/// </summary>
public enum StockReservationStatus
{
    /// <summary>
    /// Reservation is active and valid
    /// </summary>
    Active = 0,

    /// <summary>
    /// Reservation has been confirmed
    /// </summary>
    Confirmed = 1,

    /// <summary>
    /// Reservation has been cancelled
    /// </summary>
    Cancelled = 2,

    /// <summary>
    /// Reservation has expired
    /// </summary>
    Expired = 3
}