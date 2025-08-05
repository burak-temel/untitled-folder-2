using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;
using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.OrderService.Domain.Events;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.Messaging.Handlers;

/// <summary>
/// Handles OrderConfirmed events to deduct stock from available inventory
/// </summary>
public class OrderConfirmedEventHandler : EventHandlerBase<OrderConfirmedEvent>
{
    private readonly IStockService _stockService;
    private readonly IDistributedLockService _lockService;
    private readonly IMessageBus _messageBus;
    private readonly HashSet<string> _processedMessages;
    private readonly object _lockObject = new();

    // Monitoring exchange and routing keys
    private const string MonitoringExchange = "gateway.monitoring";
    private const string StockDeductedRoutingKey = "stock.deducted";
    private const string StockDeductionFailedRoutingKey = "stock.deduction.failed";

    public OrderConfirmedEventHandler(
        IStockService stockService,
        IDistributedLockService lockService,
        IMessageBus messageBus,
        ILogger<OrderConfirmedEventHandler> logger) : base(logger)
    {
        _stockService = stockService ?? throw new ArgumentNullException(nameof(stockService));
        _lockService = lockService ?? throw new ArgumentNullException(nameof(lockService));
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _processedMessages = new HashSet<string>();
    }

    protected override async Task ValidateMessageAsync(OrderConfirmedEvent message, MessageContext context)
    {
        if (message.OrderId == Guid.Empty)
            throw new ArgumentException("OrderId cannot be empty", nameof(message));

        if (message.CustomerId == Guid.Empty)
            throw new ArgumentException("CustomerId cannot be empty", nameof(message));

        if (message.OrderItems == null || !message.OrderItems.Any())
            throw new ArgumentException("Order must contain at least one item", nameof(message));

        // Check for duplicate message processing
        var messageKey = $"{message.OrderId}_{context.CorrelationId}_confirmed";
        lock (_lockObject)
        {
            if (_processedMessages.Contains(messageKey))
            {
                Logger.LogWarning("Duplicate OrderConfirmed message detected for Order {OrderId} with correlation ID {CorrelationId}",
                    message.OrderId, context.CorrelationId);
                return; // Skip processing
            }
            _processedMessages.Add(messageKey);
        }

        Logger.LogDebug("Message validation passed for OrderConfirmed {OrderId}", message.OrderId);
    }

    protected override async Task HandleEventAsync(OrderConfirmedEvent message, MessageContext context)
    {
        Logger.LogInformation("Processing stock deduction for confirmed Order {OrderId} with {ItemCount} items",
            message.OrderId, message.OrderItems.Count);

        var lockKey = $"stock_deduction_{message.OrderId}";
        var lockTimeout = TimeSpan.FromMinutes(5);

        // Use distributed lock to prevent concurrent deductions for the same order
        var distributedLock = await _lockService.AcquireLockAsync(lockKey, lockTimeout);
        if (distributedLock == null)
        {
            Logger.LogWarning("Could not acquire lock for Order {OrderId} stock deduction", message.OrderId);
            throw new InvalidOperationException($"Could not acquire lock for order {message.OrderId} stock deduction");
        }

        try
        {
            await ProcessStockDeductionAsync(message, context);
        }
        finally
        {
            // Release the lock
            await distributedLock.ReleaseAsync();
            Logger.LogDebug("Released lock for Order {OrderId}", message.OrderId);
        }
    }

    private async Task ProcessStockDeductionAsync(OrderConfirmedEvent message, MessageContext context)
    {
        var deductedItems = new List<StockDeductedItem>();
        var failedItems = new List<StockDeductionFailedItem>();

        try
        {
            // Process each item in the confirmed order
            foreach (var item in message.OrderItems)
            {
                try
                {
                    var deductionResult = await DeductStockForItemAsync(item, message, context);
                    if (deductionResult != null)
                    {
                        deductedItems.Add(deductionResult);
                    }
                    else
                    {
                        // Stock deduction failed for this item
                        failedItems.Add(new StockDeductionFailedItem
                        {
                            ProductId = item.ProductId,
                            ProductName = item.ProductName,
                            RequestedQuantity = item.Quantity,
                            FailureReason = "Failed to deduct stock - insufficient available inventory"
                        });
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Error deducting stock for Product {ProductId} in Order {OrderId}",
                        item.ProductId, message.OrderId);

                    failedItems.Add(new StockDeductionFailedItem
                    {
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        RequestedQuantity = item.Quantity,
                        FailureReason = ex.Message
                    });
                }
            }

            // Check results and publish appropriate events
            if (failedItems.Any())
            {
                await PublishStockDeductionFailedAsync(message, failedItems, deductedItems, context);
                Logger.LogWarning("Stock deduction partially failed for Order {OrderId} - {FailedCount} items failed, {SuccessCount} items succeeded",
                    message.OrderId, failedItems.Count, deductedItems.Count);
            }
            else
            {
                await PublishStockDeductedAsync(message, deductedItems, context);
                Logger.LogInformation("Stock deduction completed successfully for Order {OrderId} - {ItemCount} items processed",
                    message.OrderId, deductedItems.Count);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Critical error during stock deduction for Order {OrderId}", message.OrderId);
            
            // Send failure message for all items
            var allItemsAsFailed = message.OrderItems.Select(item => new StockDeductionFailedItem
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                RequestedQuantity = item.Quantity,
                FailureReason = "Critical system error during stock deduction"
            }).ToList();

            await PublishStockDeductionFailedAsync(message, allItemsAsFailed, deductedItems, context, ex.Message);
            throw;
        }
    }

    private async Task<StockDeductedItem?> DeductStockForItemAsync(
        OrderItemData item,
        OrderConfirmedEvent order,
        MessageContext context)
    {
        Logger.LogDebug("Attempting to deduct {Quantity} units of Product {ProductId} for confirmed Order {OrderId}",
            item.Quantity, item.ProductId, order.OrderId);

        try
        {
            // First, find existing reservations for this order item
            var existingReservations = await _stockService.GetReservationsByOrderAsync(order.OrderId);
            var itemReservation = existingReservations?
                .FirstOrDefault(r => r.ProductId == item.ProductId && r.Quantity == item.Quantity);

            if (itemReservation != null)
            {
                // Commit the existing reservation (convert reserved stock to deducted stock)
                var commitRequest = new CommitStockReservationRequestDto
                {
                    ReservationId = itemReservation.Id,
                    OrderId = order.OrderId,
                    Reason = $"Order {order.OrderNumber} confirmed - committing reserved stock"
                };

                var commitResult = await _stockService.CommitReservationAsync(commitRequest);
                
                Logger.LogDebug("Successfully committed reservation {ReservationId} for Product {ProductId} in Order {OrderId}",
                    itemReservation.Id, item.ProductId, order.OrderId);

                return new StockDeductedItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    DeductedQuantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Currency = item.Currency,
                    WarehouseId = commitResult.WarehouseId,
                    WarehouseName = commitResult.WarehouseName,
                    RemainingQuantity = commitResult.RemainingAvailableQuantity,
                    ReservationId = itemReservation.Id,
                    DeductedAt = DateTime.UtcNow
                };
            }
            else
            {
                // No existing reservation - direct stock deduction
                Logger.LogWarning("No reservation found for Product {ProductId} in Order {OrderId} - attempting direct deduction",
                    item.ProductId, order.OrderId);

                // Check if stock is available for direct deduction
                var isAvailable = await _stockService.IsAvailableAsync(item.ProductId, item.Quantity);
                if (!isAvailable)
                {
                    Logger.LogWarning("Insufficient stock for direct deduction of Product {ProductId}, requested: {Quantity}",
                        item.ProductId, item.Quantity);
                    return null;
                }

                // Perform direct stock deduction
                var deductRequest = new DeductStockRequestDto
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    OrderId = order.OrderId,
                    Reason = $"Direct deduction for confirmed order {order.OrderNumber}",
                    Reference = $"Order-{order.OrderId}"
                };

                var deductResult = await _stockService.DeductStockAsync(deductRequest);

                Logger.LogDebug("Successfully deducted {Quantity} units of Product {ProductId} directly for Order {OrderId}",
                    item.Quantity, item.ProductId, order.OrderId);

                return new StockDeductedItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    DeductedQuantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Currency = item.Currency,
                    WarehouseId = deductResult.WarehouseId,
                    WarehouseName = deductResult.WarehouseName,
                    RemainingQuantity = deductResult.RemainingAvailableQuantity,
                    ReservationId = null, // No reservation for direct deduction
                    DeductedAt = DateTime.UtcNow
                };
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error deducting stock for Product {ProductId}: {Error}",
                item.ProductId, ex.Message);
            throw;
        }
    }

    private async Task PublishStockDeductedAsync(
        OrderConfirmedEvent order,
        List<StockDeductedItem> deductedItems,
        MessageContext context)
    {
        var totalValue = deductedItems.Sum(x => x.UnitPrice * x.DeductedQuantity);
        var warehouseIds = deductedItems.Select(x => x.WarehouseId).Distinct().ToList();

        var stockDeductedMessage = new StockDeductedMessage
        {
            OrderId = order.OrderId,
            OrderNumber = order.OrderNumber,
            CustomerId = order.CustomerId,
            DeductedItems = deductedItems,
            TotalDeductedValue = totalValue,
            WarehouseIds = warehouseIds,
            DeductedAt = DateTime.UtcNow,
            CorrelationId = context.CorrelationId
        };

        var messageProperties = new MessageProperties
        {
            CorrelationId = context.CorrelationId,
            Headers = new Dictionary<string, object>
            {
                ["x-source-service"] = "StockService",
                ["x-event-type"] = "StockDeducted",
                ["x-order-id"] = order.OrderId.ToString(),
                ["x-customer-id"] = order.CustomerId.ToString(),
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            }
        };

        await _messageBus.PublishAsync(
            stockDeductedMessage,
            ECommerceTopology.EventsExchange,
            "stock.deducted",
            messageProperties);

        Logger.LogInformation("Published StockDeducted event for Order {OrderId} with {ItemCount} items, total value: {TotalValue:C}",
            order.OrderId, deductedItems.Count, totalValue);

        // Publish monitoring events for each deducted item
        foreach (var deductedItem in deductedItems)
        {
            await PublishStockDeductedMonitoringAsync(order, deductedItem, context);
        }
    }

    private async Task PublishStockDeductionFailedAsync(
        OrderConfirmedEvent order,
        List<StockDeductionFailedItem> failedItems,
        List<StockDeductedItem> partiallyDeductedItems,
        MessageContext context,
        string? additionalReason = null)
    {
        var failureReason = additionalReason ?? "One or more items could not be deducted due to insufficient stock";

        var stockDeductionFailedMessage = new StockDeductionFailedMessage
        {
            OrderId = order.OrderId,
            OrderNumber = order.OrderNumber,
            CustomerId = order.CustomerId,
            FailureReason = failureReason,
            FailedItems = failedItems,
            PartiallyDeductedItems = partiallyDeductedItems,
            CorrelationId = context.CorrelationId
        };

        var messageProperties = new MessageProperties
        {
            CorrelationId = context.CorrelationId,
            Headers = new Dictionary<string, object>
            {
                ["x-source-service"] = "StockService",
                ["x-event-type"] = "StockDeductionFailed",
                ["x-order-id"] = order.OrderId.ToString(),
                ["x-customer-id"] = order.CustomerId.ToString(),
                ["x-failure-reason"] = failureReason,
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            }
        };

        await _messageBus.PublishAsync(
            stockDeductionFailedMessage,
            ECommerceTopology.EventsExchange,
            "stock.deduction.failed",
            messageProperties);

        Logger.LogWarning("Published StockDeductionFailed event for Order {OrderId} with {FailedCount} failed items",
            order.OrderId, failedItems.Count);
    }

    private async Task PublishStockDeductedMonitoringAsync(
        OrderConfirmedEvent order,
        StockDeductedItem deductedItem,
        MessageContext context)
    {
        try
        {
            // Get current stock level for monitoring data
            var stockLevel = await _stockService.GetStockLevelAsync(deductedItem.ProductId);

            var monitoringMessage = new StockDeductedMonitoringMessage
            {
                OrderId = order.OrderId,
                ProductId = deductedItem.ProductId,
                DeductedQuantity = deductedItem.DeductedQuantity,
                WarehouseId = deductedItem.WarehouseId,
                WarehouseName = deductedItem.WarehouseName,
                RemainingQuantity = deductedItem.RemainingQuantity,
                TotalValue = deductedItem.UnitPrice * deductedItem.DeductedQuantity,
                DeductedAt = deductedItem.DeductedAt,
                CorrelationId = context.CorrelationId,
                Metadata = new Dictionary<string, object>
                {
                    ["event_type"] = "stock_deducted",
                    ["order_id"] = order.OrderId.ToString(),
                    ["product_name"] = deductedItem.ProductName,
                    ["warehouse_name"] = deductedItem.WarehouseName,
                    ["is_low_stock"] = (stockLevel?.TotalAvailableQuantity ?? 0) <= (stockLevel?.LowStockThreshold ?? 0)
                }
            };

            var messageProperties = new MessageProperties
            {
                CorrelationId = context.CorrelationId,
                Headers = new Dictionary<string, object>
                {
                    ["x-source-service"] = "StockService",
                    ["x-event-type"] = "StockDeducted",
                    ["x-order-id"] = order.OrderId.ToString(),
                    ["x-product-id"] = deductedItem.ProductId.ToString(),
                    ["x-warehouse-id"] = deductedItem.WarehouseId.ToString(),
                    ["x-published-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await _messageBus.PublishAsync(
                monitoringMessage,
                MonitoringExchange,
                StockDeductedRoutingKey,
                messageProperties);

            Logger.LogDebug("Published stock deducted monitoring event for Order {OrderId}, Product {ProductId}",
                order.OrderId, deductedItem.ProductId);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to publish stock deducted monitoring event for Order {OrderId}, Product {ProductId}",
                order.OrderId, deductedItem.ProductId);
            // Don't throw - monitoring failures shouldn't break the main flow
        }
    }

    protected override async Task OnErrorAsync(OrderConfirmedEvent message, MessageContext context, Exception exception)
    {
        Logger.LogError(exception, "Error processing OrderConfirmed event for Order {OrderId}: {Error}",
            message.OrderId, exception.Message);

        // Publish a generic failure message
        try
        {
            var failureMessage = new StockDeductionFailedMessage
            {
                OrderId = message.OrderId,
                OrderNumber = message.OrderNumber,
                CustomerId = message.CustomerId,
                FailureReason = $"Stock deduction processing error: {exception.Message}",
                FailedItems = message.OrderItems.Select(item => new StockDeductionFailedItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    RequestedQuantity = item.Quantity,
                    FailureReason = "Processing error"
                }).ToList(),
                CorrelationId = context.CorrelationId
            };

            await _messageBus.PublishAsync(
                failureMessage,
                ECommerceTopology.EventsExchange,
                "stock.deduction.failed");
        }
        catch (Exception publishEx)
        {
            Logger.LogError(publishEx, "Failed to publish error message for Order {OrderId}", message.OrderId);
        }
    }
}

// Supporting message classes - these should be moved to appropriate message/DTO projects
public class StockDeductedItem
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int DeductedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public int RemainingQuantity { get; set; }
    public Guid? ReservationId { get; set; }
    public DateTime DeductedAt { get; set; }
}

public class StockDeductionFailedItem
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int RequestedQuantity { get; set; }
    public string FailureReason { get; set; } = string.Empty;
}

public class StockDeductedMessage
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public List<StockDeductedItem> DeductedItems { get; set; } = new();
    public decimal TotalDeductedValue { get; set; }
    public List<Guid> WarehouseIds { get; set; } = new();
    public DateTime DeductedAt { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
}

public class StockDeductionFailedMessage
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string FailureReason { get; set; } = string.Empty;
    public List<StockDeductionFailedItem> FailedItems { get; set; } = new();
    public List<StockDeductedItem> PartiallyDeductedItems { get; set; } = new();
    public string CorrelationId { get; set; } = string.Empty;
}

public class StockDeductedMonitoringMessage
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int DeductedQuantity { get; set; }
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public int RemainingQuantity { get; set; }
    public decimal TotalValue { get; set; }
    public DateTime DeductedAt { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
}