using MediatR;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.OrderService.Application.Commands;

/// <summary>
/// Command to create a new order
/// </summary>
public class CreateOrderCommand : IRequest<ApiResponse<OrderDto>>
{
    /// <summary>
    /// Order creation data
    /// </summary>
    public CreateOrderDto OrderData { get; set; } = null!;

    /// <summary>
    /// Correlation ID for tracking the request
    /// </summary>
    public string? CorrelationId { get; set; }

    public CreateOrderCommand(CreateOrderDto orderData, string? correlationId = null)
    {
        OrderData = orderData;
        CorrelationId = correlationId;
    }
}

/// <summary>
/// Command to cancel an order
/// </summary>
public class CancelOrderCommand : IRequest<ApiResponse<OrderDto>>
{
    /// <summary>
    /// Order ID to cancel
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Cancellation data
    /// </summary>
    public CancelOrderDto CancellationData { get; set; } = null!;

    /// <summary>
    /// Correlation ID for tracking the request
    /// </summary>
    public string? CorrelationId { get; set; }

    public CancelOrderCommand(Guid orderId, CancelOrderDto cancellationData, string? correlationId = null)
    {
        OrderId = orderId;
        CancellationData = cancellationData;
        CorrelationId = correlationId;
    }
}

/// <summary>
/// Command to update order status
/// </summary>
public class UpdateOrderStatusCommand : IRequest<ApiResponse<OrderDto>>
{
    /// <summary>
    /// Order ID to update
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Status update data
    /// </summary>
    public UpdateOrderStatusDto StatusData { get; set; } = null!;

    /// <summary>
    /// Correlation ID for tracking the request
    /// </summary>
    public string? CorrelationId { get; set; }

    public UpdateOrderStatusCommand(Guid orderId, UpdateOrderStatusDto statusData, string? correlationId = null)
    {
        OrderId = orderId;
        StatusData = statusData;
        CorrelationId = correlationId;
    }
}

/// <summary>
/// Command to update payment information
/// </summary>
public class UpdateOrderPaymentCommand : IRequest<ApiResponse<OrderDto>>
{
    /// <summary>
    /// Order ID to update
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Payment update data
    /// </summary>
    public UpdatePaymentDto PaymentData { get; set; } = null!;

    /// <summary>
    /// Correlation ID for tracking the request
    /// </summary>
    public string? CorrelationId { get; set; }

    public UpdateOrderPaymentCommand(Guid orderId, UpdatePaymentDto paymentData, string? correlationId = null)
    {
        OrderId = orderId;
        PaymentData = paymentData;
        CorrelationId = correlationId;
    }
}