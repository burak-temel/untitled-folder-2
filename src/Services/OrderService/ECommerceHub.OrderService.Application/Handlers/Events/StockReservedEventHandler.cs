using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.OrderService.Application.Services;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.OrderService.Infrastructure.Persistence;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.OrderService.Application.Handlers.Events;

/// <summary>
/// Handles StockReservedMessage from Stock Service
/// Updates order status to Confirmed and publishes OrderStatusChangedEvent
/// </summary>
public class StockReservedEventHandler : EventHandlerBase<StockReservedMessage>
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly IMessageBus _messageBus;
    private readonly IOrderMonitoringService _monitoringService;
    private readonly ILogger<StockReservedEventHandler> _logger;

    public StockReservedEventHandler(
        IOrderUnitOfWork unitOfWork,
        IMessageBus messageBus,
        IOrderMonitoringService monitoringService,
        ILogger<StockReservedEventHandler> logger) : base(logger)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _monitoringService = monitoringService ?? throw new ArgumentNullException(nameof(monitoringService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task HandleEventAsync(StockReservedMessage eventMessage, MessageContext context)
    {
        _logger.LogInformation("Processing StockReservedMessage for order {OrderId} with correlation ID {CorrelationId}",
            eventMessage.OrderId, context.CorrelationId);

        try
        {
            // Get the order from the database
            var order = await _unitOfWork.Orders.GetByIdAsync(eventMessage.OrderId);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found when processing StockReservedMessage", eventMessage.OrderId);
                return;
            }

            // Check if order is in a valid state to be confirmed
            if (order.Status != OrderStatus.Pending)
            {
                _logger.LogWarning("Order {OrderId} is in {CurrentStatus} status, cannot confirm. Expected status: Pending",
                    eventMessage.OrderId, order.Status);
                return;
            }

            var previousStatus = order.Status;

            // Update order status to Confirmed
            order.Status = OrderStatus.Confirmed;
            order.UpdatedAt = DateTime.UtcNow;

            // Store reservation information
            order.StockReservationId = eventMessage.ReservationId;
            order.StockReservationExpiresAt = eventMessage.ExpiresAt;

            // Update the order in the database
            await _unitOfWork.Orders.UpdateAsync(order);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Order {OrderId} status updated from {PreviousStatus} to {NewStatus}",
                eventMessage.OrderId, previousStatus, order.Status);

            // Publish OrderStatusChangedEvent
            var statusChangedEvent = new OrderStatusChangedMessage
            {
                CorrelationId = context.CorrelationId ?? Guid.NewGuid().ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                CustomerEmail = order.CustomerInfo.Email,
                PreviousStatus = previousStatus.ToString(),
                NewStatus = order.Status.ToString(),
                Timestamp = DateTime.UtcNow
            };

            await _messageBus.PublishAsync(
                statusChangedEvent,
                "orders.events",
                "order.status.changed",
                new MessageProperties
                {
                    CorrelationId = statusChangedEvent.CorrelationId,
                    Headers = new Dictionary<string, object>
                    {
                        ["x-event-type"] = "OrderStatusChanged",
                        ["x-order-id"] = order.Id.ToString(),
                        ["x-previous-status"] = previousStatus.ToString(),
                        ["x-new-status"] = order.Status.ToString(),
                        ["x-published-by"] = "OrderService",
                        ["x-published-at"] = DateTime.UtcNow.ToString("O")
                    }
                });

            _logger.LogInformation("Published OrderStatusChangedEvent for order {OrderId} with correlation ID {CorrelationId}",
                order.Id, statusChangedEvent.CorrelationId);

            // Publish monitoring event for order confirmation
            await _monitoringService.PublishOrderConfirmedAsync(order, context.CorrelationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing StockReservedMessage for order {OrderId}: {Error}",
                eventMessage.OrderId, ex.Message);
            throw; // Re-throw to trigger retry mechanism
        }
    }

    protected override async Task ValidateMessageAsync(StockReservedMessage message, MessageContext context)
    {
        if (message == null)
        {
            throw new ArgumentNullException(nameof(message), "StockReservedMessage cannot be null");
        }

        if (message.OrderId == Guid.Empty)
        {
            throw new ArgumentException("OrderId cannot be empty", nameof(message));
        }

        if (string.IsNullOrWhiteSpace(message.ReservationId))
        {
            throw new ArgumentException("ReservationId cannot be null or empty", nameof(message));
        }

        if (message.ExpiresAt <= DateTime.UtcNow)
        {
            _logger.LogWarning("Stock reservation for order {OrderId} has already expired at {ExpiresAt}",
                message.OrderId, message.ExpiresAt);
        }

        await base.ValidateMessageAsync(message, context);
    }

    protected override async Task OnErrorAsync(StockReservedMessage message, MessageContext context, Exception exception)
    {
        _logger.LogError(exception, "Failed to process StockReservedMessage for order {OrderId}. Message will be retried.",
            message.OrderId);

        // Could implement dead letter queue handling or notification here
        await base.OnErrorAsync(message, context, exception);
    }
}