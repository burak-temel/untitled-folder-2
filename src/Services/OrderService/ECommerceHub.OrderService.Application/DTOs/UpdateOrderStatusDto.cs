using System.ComponentModel.DataAnnotations;
using ECommerceHub.OrderService.Domain.Enums;

namespace ECommerceHub.OrderService.Application.DTOs;

/// <summary>
/// DTO for updating order status
/// </summary>
public class UpdateOrderStatusDto
{
    /// <summary>
    /// New status for the order
    /// </summary>
    [Required]
    public OrderStatus Status { get; set; }

    /// <summary>
    /// Reason for the status change
    /// </summary>
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// Tracking number (required when shipping)
    /// </summary>
    [MaxLength(100)]
    public string? TrackingNumber { get; set; }

    /// <summary>
    /// Expected delivery date (optional when shipping)
    /// </summary>
    public DateTime? ExpectedDeliveryDate { get; set; }
}

/// <summary>
/// DTO for cancelling an order
/// </summary>
public class CancelOrderDto
{
    /// <summary>
    /// Reason for cancellation
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Whether to process refund automatically
    /// </summary>
    public bool ProcessRefund { get; set; } = true;
}

/// <summary>
/// DTO for updating payment information
/// </summary>
public class UpdatePaymentDto
{
    /// <summary>
    /// Payment status
    /// </summary>
    [Required]
    public PaymentStatus PaymentStatus { get; set; }

    /// <summary>
    /// Payment method used
    /// </summary>
    [MaxLength(50)]
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// Payment transaction ID
    /// </summary>
    [MaxLength(100)]
    public string? TransactionId { get; set; }
}

/// <summary>
/// DTO for order summary (used in lists)
/// </summary>
public class OrderSummaryDto
{
    /// <summary>
    /// Unique identifier for the order
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Unique order number for customer reference
    /// </summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>
    /// Customer identifier who placed the order
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Customer name
    /// </summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// Current status of the order
    /// </summary>
    public OrderStatus Status { get; set; }

    /// <summary>
    /// Payment status of the order
    /// </summary>
    public PaymentStatus PaymentStatus { get; set; }

    /// <summary>
    /// Total amount of the order
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Number of items in the order
    /// </summary>
    public int ItemCount { get; set; }

    /// <summary>
    /// Date when order was placed
    /// </summary>
    public DateTime OrderDate { get; set; }

    /// <summary>
    /// Date when the order was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}