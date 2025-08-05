using ECommerceHub.Shared.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;

namespace ECommerceHub.StockService.Domain.Entities;

/// <summary>
/// Represents a temporary stock reservation for an order
/// </summary>
public class StockReservation : BaseEntity
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; private set; }

    /// <summary>
    /// Warehouse identifier
    /// </summary>
    public Guid WarehouseId { get; private set; }

    /// <summary>
    /// Order identifier that this reservation is for
    /// </summary>
    public Guid OrderId { get; private set; }

    /// <summary>
    /// Order line item identifier
    /// </summary>
    public Guid? OrderLineItemId { get; private set; }

    /// <summary>
    /// Reserved quantity
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// When the reservation expires
    /// </summary>
    public DateTime ExpiresAt { get; private set; }

    /// <summary>
    /// Current status of the reservation
    /// </summary>
    public StockReservationStatus Status { get; private set; }

    /// <summary>
    /// Reference for tracking (order number, etc.)
    /// </summary>
    public string? Reference { get; private set; }

    /// <summary>
    /// Reason for the reservation
    /// </summary>
    public string? Reason { get; private set; }

    /// <summary>
    /// When the reservation was confirmed (if applicable)
    /// </summary>
    public DateTime? ConfirmedAt { get; private set; }

    /// <summary>
    /// When the reservation was cancelled (if applicable)
    /// </summary>
    public DateTime? CancelledAt { get; private set; }

    /// <summary>
    /// Navigation property to Product
    /// </summary>
    public Product Product { get; private set; } = null!;

    /// <summary>
    /// Navigation property to Warehouse
    /// </summary>
    public Warehouse Warehouse { get; private set; } = null!;

    /// <summary>
    /// Whether the reservation is active (not expired, confirmed, or cancelled)
    /// </summary>
    public bool IsActive => Status == StockReservationStatus.Active && !IsExpired;

    /// <summary>
    /// Whether the reservation has expired
    /// </summary>
    public bool IsExpired => DateTime.UtcNow > ExpiresAt;

    // Private constructor for EF Core
    private StockReservation()
    {
    }

    /// <summary>
    /// Creates a new stock reservation
    /// </summary>
    public StockReservation(
        Guid productId,
        Guid warehouseId,
        Guid orderId,
        int quantity,
        TimeSpan expirationTime,
        Guid? orderLineItemId = null,
        string? reference = null,
        string? reason = null)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product ID cannot be empty", nameof(productId));

        if (warehouseId == Guid.Empty)
            throw new ArgumentException("Warehouse ID cannot be empty", nameof(warehouseId));

        if (orderId == Guid.Empty)
            throw new ArgumentException("Order ID cannot be empty", nameof(orderId));

        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        if (expirationTime <= TimeSpan.Zero)
            throw new ArgumentException("Expiration time must be positive", nameof(expirationTime));

        ProductId = productId;
        WarehouseId = warehouseId;
        OrderId = orderId;
        OrderLineItemId = orderLineItemId;
        Quantity = quantity;
        ExpiresAt = DateTime.UtcNow.Add(expirationTime);
        Status = StockReservationStatus.Active;
        Reference = reference?.Trim();
        Reason = reason?.Trim();
    }

    /// <summary>
    /// Extends the reservation expiration time
    /// </summary>
    public void ExtendReservation(TimeSpan additionalTime)
    {
        if (Status != StockReservationStatus.Active)
            throw new InvalidOperationException($"Cannot extend reservation with status: {Status}");

        if (additionalTime <= TimeSpan.Zero)
            throw new ArgumentException("Additional time must be positive", nameof(additionalTime));

        ExpiresAt = ExpiresAt.Add(additionalTime);
        UpdateTimestamp();
    }

    /// <summary>
    /// Confirms the reservation (typically when order is confirmed)
    /// </summary>
    public void Confirm()
    {
        if (Status != StockReservationStatus.Active)
            throw new InvalidOperationException($"Cannot confirm reservation with status: {Status}");

        if (IsExpired)
            throw new InvalidOperationException("Cannot confirm expired reservation");

        Status = StockReservationStatus.Confirmed;
        ConfirmedAt = DateTime.UtcNow;
        UpdateTimestamp();
    }

    /// <summary>
    /// Cancels the reservation
    /// </summary>
    public void Cancel(string? reason = null)
    {
        if (Status == StockReservationStatus.Cancelled)
            return;

        if (Status == StockReservationStatus.Confirmed)
            throw new InvalidOperationException("Cannot cancel confirmed reservation");

        Status = StockReservationStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Reason = reason.Trim();
        }
        UpdateTimestamp();
    }

    /// <summary>
    /// Marks the reservation as expired
    /// </summary>
    public void MarkAsExpired()
    {
        if (Status != StockReservationStatus.Active)
            return;

        Status = StockReservationStatus.Expired;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the reservation quantity (if allowed)
    /// </summary>
    public void UpdateQuantity(int newQuantity)
    {
        if (Status != StockReservationStatus.Active)
            throw new InvalidOperationException($"Cannot update quantity for reservation with status: {Status}");

        if (IsExpired)
            throw new InvalidOperationException("Cannot update quantity for expired reservation");

        if (newQuantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(newQuantity));

        Quantity = newQuantity;
        UpdateTimestamp();
    }

    /// <summary>
    /// Gets the remaining time before expiration
    /// </summary>
    public TimeSpan GetRemainingTime()
    {
        var remaining = ExpiresAt - DateTime.UtcNow;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    /// <summary>
    /// Checks if the reservation will expire soon
    /// </summary>
    public bool IsExpiringSoon(TimeSpan threshold)
    {
        return GetRemainingTime() <= threshold;
    }
}