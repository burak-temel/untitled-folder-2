using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.OrderService.Application.Services;

/// <summary>
/// Interface for order business logic service
/// </summary>
public interface IOrderService
{
    /// <summary>
    /// Creates a new order with stock reservation and validation
    /// </summary>
    /// <param name="orderData">Order creation data</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created order</returns>
    Task<Order> CreateOrderAsync(CreateOrderDto orderData, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels an existing order and releases stock
    /// </summary>
    /// <param name="orderId">Order ID to cancel</param>
    /// <param name="cancellationData">Cancellation details</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cancelled order</returns>
    Task<Order> CancelOrderAsync(Guid orderId, CancelOrderDto cancellationData, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates order status with business rule validation
    /// </summary>
    /// <param name="orderId">Order ID to update</param>
    /// <param name="statusData">Status update data</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated order</returns>
    Task<Order> UpdateOrderStatusAsync(Guid orderId, UpdateOrderStatusDto statusData, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates payment information for an order
    /// </summary>
    /// <param name="orderId">Order ID to update</param>
    /// <param name="paymentData">Payment update data</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated order</returns>
    Task<Order> UpdateOrderPaymentAsync(Guid orderId, UpdatePaymentDto paymentData, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates customer eligibility for placing orders
    /// </summary>
    /// <param name="customerId">Customer ID to validate</param>
    /// <param name="orderAmount">Order amount to validate against credit limit</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if customer is eligible</returns>
    Task<bool> ValidateCustomerAsync(Guid customerId, decimal orderAmount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reserves stock for order items
    /// </summary>
    /// <param name="orderItems">Items to reserve stock for</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Reservation ID if successful</returns>
    Task<string> ReserveStockAsync(List<CreateOrderItemDto> orderItems, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases reserved stock
    /// </summary>
    /// <param name="reservationId">Reservation ID to release</param>
    /// <param name="orderItems">Items to release</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if successful</returns>
    Task<bool> ReleaseStockAsync(string reservationId, List<OrderItemDto> orderItems, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes payment for an order
    /// </summary>
    /// <param name="order">Order to process payment for</param>
    /// <param name="paymentMethod">Payment method to use</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Payment result</returns>
    Task<PaymentResult> ProcessPaymentAsync(Order order, string paymentMethod, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates order totals including taxes and shipping
    /// </summary>
    /// <param name="orderItems">Order items</param>
    /// <param name="shippingAddress">Shipping address for tax calculation</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order totals</returns>
    Task<OrderTotals> CalculateOrderTotalsAsync(List<CreateOrderItemDto> orderItems, AddressDto shippingAddress, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies business rules validation for order creation
    /// </summary>
    /// <param name="orderData">Order data to validate</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Validation result</returns>
    Task<BusinessRuleValidationResult> ValidateBusinessRulesAsync(CreateOrderDto orderData, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of payment processing
/// </summary>
public class PaymentResult
{
    public bool IsSuccessful { get; set; }
    public string? TransactionId { get; set; }
    public string? FailureReason { get; set; }
    public string? ErrorCode { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Order totals calculation result
/// </summary>
public class OrderTotals
{
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";
}

/// <summary>
/// Business rule validation result
/// </summary>
public class BusinessRuleValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();

    public static BusinessRuleValidationResult Success() => new() { IsValid = true };
    
    public static BusinessRuleValidationResult Failure(params string[] errors) => new() 
    { 
        IsValid = false, 
        Errors = errors.ToList() 
    };
}