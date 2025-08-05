using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.OrderService.Domain.Entities;

namespace ECommerceHub.OrderService.Application.Services;

/// <summary>
/// Interface for publishing order monitoring events to the gateway.monitoring exchange
/// </summary>
public interface IOrderMonitoringService
{
    /// <summary>
    /// Publishes order created monitoring event
    /// </summary>
    /// <param name="order">The created order</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task PublishOrderCreatedAsync(Order order, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes order confirmed monitoring event
    /// </summary>
    /// <param name="order">The confirmed order</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task PublishOrderConfirmedAsync(Order order, string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes order cancelled monitoring event
    /// </summary>
    /// <param name="order">The cancelled order</param>
    /// <param name="reason">Cancellation reason</param>
    /// <param name="correlationId">Correlation ID for tracking</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task PublishOrderCancelledAsync(Order order, string reason, string? correlationId = null, CancellationToken cancellationToken = default);
}