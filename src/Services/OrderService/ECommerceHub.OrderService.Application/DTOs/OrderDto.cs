using ECommerceHub.OrderService.Domain.Enums;

namespace ECommerceHub.OrderService.Application.DTOs;

/// <summary>
/// DTO for order response
/// </summary>
public class OrderDto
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
    /// Customer information
    /// </summary>
    public CustomerInfoDto CustomerInfo { get; set; } = null!;

    /// <summary>
    /// Shipping address for the order
    /// </summary>
    public AddressDto ShippingAddress { get; set; } = null!;

    /// <summary>
    /// Billing address for the order
    /// </summary>
    public AddressDto BillingAddress { get; set; } = null!;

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
    /// Currency code for all amounts
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Subtotal before taxes and shipping
    /// </summary>
    public decimal SubTotal { get; set; }

    /// <summary>
    /// Tax amount
    /// </summary>
    public decimal TaxAmount { get; set; }

    /// <summary>
    /// Shipping cost
    /// </summary>
    public decimal ShippingAmount { get; set; }

    /// <summary>
    /// Discount amount applied
    /// </summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// Date when order was placed
    /// </summary>
    public DateTime OrderDate { get; set; }

    /// <summary>
    /// Expected delivery date
    /// </summary>
    public DateTime? ExpectedDeliveryDate { get; set; }

    /// <summary>
    /// Date when order was shipped
    /// </summary>
    public DateTime? ShippedDate { get; set; }

    /// <summary>
    /// Date when order was delivered
    /// </summary>
    public DateTime? DeliveredDate { get; set; }

    /// <summary>
    /// Date when order was cancelled
    /// </summary>
    public DateTime? CancelledDate { get; set; }

    /// <summary>
    /// Reason for cancellation
    /// </summary>
    public string? CancellationReason { get; set; }

    /// <summary>
    /// Order notes or special instructions
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Tracking number for shipment
    /// </summary>
    public string? TrackingNumber { get; set; }

    /// <summary>
    /// Payment method used
    /// </summary>
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// Payment transaction ID
    /// </summary>
    public string? PaymentTransactionId { get; set; }

    /// <summary>
    /// Order items
    /// </summary>
    public List<OrderItemDto> OrderItems { get; set; } = new();

    /// <summary>
    /// Date when the order was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Date when the order was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// DTO for order item response
/// </summary>
public class OrderItemDto
{
    /// <summary>
    /// Unique identifier for the order item
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product name at the time of order
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Product SKU (Stock Keeping Unit)
    /// </summary>
    public string? ProductSku { get; set; }

    /// <summary>
    /// Unit price at the time of order
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Quantity ordered
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Discount amount applied to this item
    /// </summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// Total price for this item (UnitPrice * Quantity - DiscountAmount)
    /// </summary>
    public decimal TotalPrice { get; set; }
}