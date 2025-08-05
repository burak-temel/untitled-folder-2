namespace ECommerceHub.OrderService.Domain.Enums;

/// <summary>
/// Represents the payment status of an order
/// </summary>
public enum PaymentStatus
{
    /// <summary>
    /// Payment is pending
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Payment has been authorized but not captured
    /// </summary>
    Authorized = 1,

    /// <summary>
    /// Payment has been completed successfully
    /// </summary>
    Paid = 2,

    /// <summary>
    /// Payment failed
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Payment was cancelled
    /// </summary>
    Cancelled = 4,

    /// <summary>
    /// Payment has been refunded
    /// </summary>
    Refunded = 5,

    /// <summary>
    /// Partial refund has been issued
    /// </summary>
    PartiallyRefunded = 6
}