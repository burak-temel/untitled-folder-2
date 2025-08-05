using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.OrderService.Application.Services;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.OrderService.Infrastructure.Persistence;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.OrderService.Application.Handlers.Events;

/// <summary>
/// Handles StockAvailabilityConfirmedMessage from Stock Service
/// Proceeds with order creation when stock is available
/// </summary>
public class StockAvailabilityConfirmedEventHandler : EventHandlerBase<StockAvailabilityConfirmedMessage>
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly IMessageBus _messageBus;
    private readonly IOrderMonitoringService _monitoringService;
    private readonly IOrderMetricsService _metricsService;
    private readonly ILogger<StockAvailabilityConfirmedEventHandler> _logger;

    public StockAvailabilityConfirmedEventHandler(
        IOrderUnitOfWork unitOfWork,
        IMessageBus messageBus,
        IOrderMonitoringService monitoringService,
        IOrderMetricsService metricsService,
        ILogger<StockAvailabilityConfirmedEventHandler> logger) : base(logger)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _monitoringService = monitoringService ?? throw new ArgumentNullException(nameof(monitoringService));
        _metricsService = metricsService ?? throw new ArgumentNullException(nameof(metricsService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task HandleEventAsync(StockAvailabilityConfirmedMessage eventMessage, MessageContext context)
    {
        _logger.LogInformation("Processing StockAvailabilityConfirmedMessage for order {OrderId} with correlation ID {CorrelationId}",
            eventMessage.OrderId, context.CorrelationId);

        try
        {
            // Get the order from the database
            var order = await _unitOfWork.Orders.GetByIdAsync(eventMessage.OrderId);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found when processing StockAvailabilityConfirmedMessage", eventMessage.OrderId);
                return;
            }

            // Check if order is in a valid state to proceed
            if (order.Status != OrderStatus.Pending)
            {
                _logger.LogWarning("Order {OrderId} is in {CurrentStatus} status, cannot proceed. Expected status: Pending",
                    eventMessage.OrderId, order.Status);
                return;
            }

            if (!eventMessage.AllItemsAvailable)
            {
                _logger.LogWarning("Not all items are available for order {OrderId}, cannot proceed", eventMessage.OrderId);
                return;
            }

            // Update order status and add stock check information
            order.StockCheckCompletedAt = DateTime.UtcNow;
            order.IsStockAvailable = true;

            // Now that stock is confirmed, proceed with stock reservation
            var reservationItems = order.OrderItems.Select(item => new StockReservationItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity
            }).ToList();

            var reserveStockRequest = new ReserveStockRequest
            {
                CorrelationId = context.CorrelationId ?? Guid.NewGuid().ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Items = reservationItems,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            };

            // Publish stock reservation request
            await _messageBus.PublishAsync(
                reserveStockRequest,
                "stock.events",
                "stock.reserve",
                new MessageProperties
                {
                    CorrelationId = reserveStockRequest.CorrelationId,
                    Headers = new Dictionary<string, object>
                    {
                        ["x-event-type"] = "StockReservationRequested",
                        ["x-order-id"] = order.Id.ToString(),
                        ["x-published-by"] = "OrderService",
                        ["x-published-at"] = DateTime.UtcNow.ToString("O")
                    }
                });

            await _unitOfWork.Orders.UpdateAsync(order);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Stock availability confirmed for order {OrderId}, reservation request sent", eventMessage.OrderId);

            // Record metrics
            _metricsService.RecordStockCheckCompleted(order, true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing StockAvailabilityConfirmedMessage for order {OrderId}: {Error}",
                eventMessage.OrderId, ex.Message);
            throw;
        }
    }

    protected override async Task ValidateMessageAsync(StockAvailabilityConfirmedMessage message, MessageContext context)
    {
        if (message == null)
        {
            throw new ArgumentNullException(nameof(message), "StockAvailabilityConfirmedMessage cannot be null");
        }

        if (message.OrderId == Guid.Empty)
        {
            throw new ArgumentException("OrderId cannot be empty", nameof(message));
        }

        await base.ValidateMessageAsync(message, context);
    }
}

/// <summary>
/// Handles StockAvailabilityFailedMessage from Stock Service
/// Cancels or holds order when stock is insufficient
/// </summary>
public class StockAvailabilityFailedEventHandler : EventHandlerBase<StockAvailabilityFailedMessage>
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly IMessageBus _messageBus;
    private readonly IOrderMonitoringService _monitoringService;
    private readonly IOrderMetricsService _metricsService;
    private readonly ILogger<StockAvailabilityFailedEventHandler> _logger;

    public StockAvailabilityFailedEventHandler(
        IOrderUnitOfWork unitOfWork,
        IMessageBus messageBus,
        IOrderMonitoringService monitoringService,
        IOrderMetricsService metricsService,
        ILogger<StockAvailabilityFailedEventHandler> logger) : base(logger)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _monitoringService = monitoringService ?? throw new ArgumentNullException(nameof(monitoringService));
        _metricsService = metricsService ?? throw new ArgumentNullException(nameof(metricsService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task HandleEventAsync(StockAvailabilityFailedMessage eventMessage, MessageContext context)
    {
        _logger.LogInformation("Processing StockAvailabilityFailedMessage for order {OrderId} with correlation ID {CorrelationId}",
            eventMessage.OrderId, context.CorrelationId);

        try
        {
            // Get the order from the database
            var order = await _unitOfWork.Orders.GetByIdAsync(eventMessage.OrderId);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found when processing StockAvailabilityFailedMessage", eventMessage.OrderId);
                return;
            }

            // Check if order is in a valid state
            if (order.Status != OrderStatus.Pending)
            {
                _logger.LogWarning("Order {OrderId} is in {CurrentStatus} status, cannot process stock failure. Expected status: Pending",
                    eventMessage.OrderId, order.Status);
                return;
            }

            var previousStatus = order.Status;

            // Update order with stock check information
            order.StockCheckCompletedAt = DateTime.UtcNow;
            order.IsStockAvailable = false;
            order.StockFailureReason = eventMessage.Reason;

            // Cancel the order due to insufficient stock
            order.Cancel($"Insufficient stock: {eventMessage.Reason}");

            await _unitOfWork.Orders.UpdateAsync(order);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Order {OrderId} cancelled due to insufficient stock. Reason: {Reason}",
                eventMessage.OrderId, eventMessage.Reason);

            // Publish order cancelled event
            var orderCancelledMessage = new OrderCancelledMessage
            {
                CorrelationId = context.CorrelationId ?? Guid.NewGuid().ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                CustomerEmail = order.CustomerInfo.Email,
                Reason = $"Insufficient stock: {eventMessage.Reason}",
                ProcessRefund = false, // No payment processed yet
                Items = order.OrderItems.Select(item => new OrderItemMessage
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    ProductSku = item.ProductSku,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice.Amount,
                    TotalPrice = item.TotalPrice.Amount
                }).ToList(),
                RefundAmount = 0m,
                Currency = order.TotalAmount.Currency,
                Timestamp = DateTime.UtcNow
            };

            await _messageBus.PublishAsync(
                orderCancelledMessage,
                "orders.events",
                "order.cancelled",
                new MessageProperties
                {
                    CorrelationId = orderCancelledMessage.CorrelationId,
                    Headers = new Dictionary<string, object>
                    {
                        ["x-event-type"] = "OrderCancelled",
                        ["x-order-id"] = order.Id.ToString(),
                        ["x-cancellation-reason"] = "InsufficientStock",
                        ["x-published-by"] = "OrderService",
                        ["x-published-at"] = DateTime.UtcNow.ToString("O")
                    }
                });

            // Publish order status changed event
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

            // Publish monitoring events
            await _monitoringService.PublishOrderCancelledAsync(order, eventMessage.Reason, context.CorrelationId);

            // Record metrics
            _metricsService.RecordStockCheckCompleted(order, false);
            _metricsService.RecordOrderCancelled(order, eventMessage.Reason);

            _logger.LogInformation("Published OrderCancelledEvent for order {OrderId} due to insufficient stock", order.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing StockAvailabilityFailedMessage for order {OrderId}: {Error}",
                eventMessage.OrderId, ex.Message);
            throw;
        }
    }

    protected override async Task ValidateMessageAsync(StockAvailabilityFailedMessage message, MessageContext context)
    {
        if (message == null)
        {
            throw new ArgumentNullException(nameof(message), "StockAvailabilityFailedMessage cannot be null");
        }

        if (message.OrderId == Guid.Empty)
        {
            throw new ArgumentException("OrderId cannot be empty", nameof(message));
        }

        if (string.IsNullOrWhiteSpace(message.Reason))
        {
            throw new ArgumentException("Reason cannot be null or empty", nameof(message));
        }

        await base.ValidateMessageAsync(message, context);
    }
}