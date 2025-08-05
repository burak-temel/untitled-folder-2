using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.Shared.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.OrderService.Application.Services;

/// <summary>
/// Service for publishing order monitoring events to the gateway.monitoring exchange
/// </summary>
public class OrderMonitoringService : IOrderMonitoringService
{
    private readonly IMessageBus _messageBus;
    private readonly ILogger<OrderMonitoringService> _logger;

    private const string MonitoringExchange = "gateway.monitoring";

    public OrderMonitoringService(
        IMessageBus messageBus,
        ILogger<OrderMonitoringService> logger)
    {
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task PublishOrderCreatedAsync(Order order, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Publishing order created monitoring event for order {OrderId}", order.Id);

        try
        {
            var monitoringEvent = new OrderCreatedMonitoringEvent
            {
                CorrelationId = correlationId ?? Guid.NewGuid().ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                Data = new Dictionary<string, object>
                {
                    ["TotalAmount"] = order.TotalAmount.Amount,
                    ["Currency"] = order.TotalAmount.Currency,
                    ["ItemCount"] = order.OrderItems.Count,
                    ["Status"] = order.Status.ToString(),
                    ["CustomerEmail"] = order.CustomerInfo.Email,
                    ["CustomerName"] = $"{order.CustomerInfo.FirstName} {order.CustomerInfo.LastName}",
                    ["CreatedAt"] = order.CreatedAt,
                    ["PaymentStatus"] = order.PaymentStatus.ToString()
                }
            };

            var properties = new MessageProperties
            {
                CorrelationId = monitoringEvent.CorrelationId,
                Headers = new Dictionary<string, object>
                {
                    ["x-event-type"] = "OrderCreated",
                    ["x-source"] = "OrderService",
                    ["x-order-id"] = order.Id.ToString(),
                    ["x-customer-id"] = order.CustomerId.ToString(),
                    ["x-published-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await _messageBus.PublishAsync(
                monitoringEvent,
                MonitoringExchange,
                "order.created",
                properties,
                cancellationToken);

            _logger.LogInformation("Successfully published order created monitoring event for order {OrderId} with correlation ID {CorrelationId}",
                order.Id, monitoringEvent.CorrelationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish order created monitoring event for order {OrderId}: {Error}",
                order.Id, ex.Message);
            // Don't rethrow - monitoring failures shouldn't break the main flow
        }
    }

    public async Task PublishOrderConfirmedAsync(Order order, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Publishing order confirmed monitoring event for order {OrderId}", order.Id);

        try
        {
            var monitoringEvent = new OrderConfirmedMonitoringEvent
            {
                CorrelationId = correlationId ?? Guid.NewGuid().ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                Data = new Dictionary<string, object>
                {
                    ["TotalAmount"] = order.TotalAmount.Amount,
                    ["Currency"] = order.TotalAmount.Currency,
                    ["ItemCount"] = order.OrderItems.Count,
                    ["Status"] = order.Status.ToString(),
                    ["CustomerEmail"] = order.CustomerInfo.Email,
                    ["CustomerName"] = $"{order.CustomerInfo.FirstName} {order.CustomerInfo.LastName}",
                    ["ConfirmedAt"] = order.UpdatedAt,
                    ["PaymentStatus"] = order.PaymentStatus.ToString(),
                    ["StockReservationId"] = order.StockReservationId ?? string.Empty,
                    ["StockReservationExpiresAt"] = order.StockReservationExpiresAt?.ToString("O") ?? string.Empty
                }
            };

            var properties = new MessageProperties
            {
                CorrelationId = monitoringEvent.CorrelationId,
                Headers = new Dictionary<string, object>
                {
                    ["x-event-type"] = "OrderConfirmed",
                    ["x-source"] = "OrderService",
                    ["x-order-id"] = order.Id.ToString(),
                    ["x-customer-id"] = order.CustomerId.ToString(),
                    ["x-published-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await _messageBus.PublishAsync(
                monitoringEvent,
                MonitoringExchange,
                "order.confirmed",
                properties,
                cancellationToken);

            _logger.LogInformation("Successfully published order confirmed monitoring event for order {OrderId} with correlation ID {CorrelationId}",
                order.Id, monitoringEvent.CorrelationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish order confirmed monitoring event for order {OrderId}: {Error}",
                order.Id, ex.Message);
            // Don't rethrow - monitoring failures shouldn't break the main flow
        }
    }

    public async Task PublishOrderCancelledAsync(Order order, string reason, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Publishing order cancelled monitoring event for order {OrderId}", order.Id);

        try
        {
            var monitoringEvent = new OrderCancelledMonitoringEvent
            {
                CorrelationId = correlationId ?? Guid.NewGuid().ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                Reason = reason,
                Data = new Dictionary<string, object>
                {
                    ["TotalAmount"] = order.TotalAmount.Amount,
                    ["Currency"] = order.TotalAmount.Currency,
                    ["ItemCount"] = order.OrderItems.Count,
                    ["Status"] = order.Status.ToString(),
                    ["CustomerEmail"] = order.CustomerInfo.Email,
                    ["CustomerName"] = $"{order.CustomerInfo.FirstName} {order.CustomerInfo.LastName}",
                    ["CancelledAt"] = order.UpdatedAt,
                    ["PaymentStatus"] = order.PaymentStatus.ToString(),
                    ["CancellationReason"] = reason
                }
            };

            var properties = new MessageProperties
            {
                CorrelationId = monitoringEvent.CorrelationId,
                Headers = new Dictionary<string, object>
                {
                    ["x-event-type"] = "OrderCancelled",
                    ["x-source"] = "OrderService",
                    ["x-order-id"] = order.Id.ToString(),
                    ["x-customer-id"] = order.CustomerId.ToString(),
                    ["x-published-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await _messageBus.PublishAsync(
                monitoringEvent,
                MonitoringExchange,
                "order.cancelled",
                properties,
                cancellationToken);

            _logger.LogInformation("Successfully published order cancelled monitoring event for order {OrderId} with correlation ID {CorrelationId}",
                order.Id, monitoringEvent.CorrelationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish order cancelled monitoring event for order {OrderId}: {Error}",
                order.Id, ex.Message);
            // Don't rethrow - monitoring failures shouldn't break the main flow
        }
    }
}