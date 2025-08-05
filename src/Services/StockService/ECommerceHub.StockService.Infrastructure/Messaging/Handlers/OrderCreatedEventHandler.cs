using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;
using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Infrastructure.Messaging.Messages;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace ECommerceHub.StockService.Infrastructure.Messaging.Handlers;

/// <summary>
/// Handles OrderCreated events to reserve stock for new orders
/// </summary>
public class OrderCreatedEventHandler : EventHandlerBase<OrderCreatedMessage>
{
    // Monitoring exchange and routing keys
    private const string MonitoringExchange = "gateway.monitoring";
    private const string StockReservedRoutingKey = "stock.reserved";
    private const string StockReservationFailedRoutingKey = "stock.reservation.failed";
    private readonly IStockService _stockService;
    private readonly IDistributedLockService _lockService;
    private readonly IMessageBus _messageBus;
    private readonly HashSet<string> _processedMessages;
    private readonly object _lockObject = new();

    public OrderCreatedEventHandler(
        IStockService stockService,
        IDistributedLockService lockService,
        IMessageBus messageBus,
        ILogger<OrderCreatedEventHandler> logger) : base(logger)
    {
        _stockService = stockService ?? throw new ArgumentNullException(nameof(stockService));
        _lockService = lockService ?? throw new ArgumentNullException(nameof(lockService));
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _processedMessages = new HashSet<string>();
    }

    protected override async Task ValidateMessageAsync(OrderCreatedMessage message, MessageContext context)
    {
        if (message.OrderId == Guid.Empty)
            throw new ArgumentException("OrderId cannot be empty", nameof(message));

        if (message.CustomerId == Guid.Empty)
            throw new ArgumentException("CustomerId cannot be empty", nameof(message));

        if (message.Items == null || !message.Items.Any())
            throw new ArgumentException("Order must contain at least one item", nameof(message));

        // Check for duplicate message processing
        var messageKey = $"{message.OrderId}_{context.CorrelationId}";
        lock (_lockObject)
        {
            if (_processedMessages.Contains(messageKey))
            {
                Logger.LogWarning("Duplicate message detected for Order {OrderId} with correlation ID {CorrelationId}",
                    message.OrderId, context.CorrelationId);
                return; // Skip processing
            }
            _processedMessages.Add(messageKey);
        }

        Logger.LogDebug("Message validation passed for Order {OrderId}", message.OrderId);
    }

    protected override async Task HandleEventAsync(OrderCreatedMessage message, MessageContext context)
    {
        Logger.LogInformation("Processing stock reservation for Order {OrderId} with {ItemCount} items",
            message.OrderId, message.Items.Count);

        var lockKey = $"stock_reservation_{message.OrderId}";
        var lockTimeout = TimeSpan.FromMinutes(5);

        // Use distributed lock to prevent concurrent reservations for the same order
        var distributedLock = await _lockService.AcquireLockAsync(lockKey, lockTimeout);
        if (distributedLock == null)
        {
            Logger.LogWarning("Could not acquire lock for Order {OrderId} stock reservation", message.OrderId);
            throw new InvalidOperationException($"Could not acquire lock for order {message.OrderId}");
        }

        try
        {
            await ProcessStockReservationAsync(message, context);
        }
        finally
        {
            // Release the lock
            await distributedLock.ReleaseAsync();
            Logger.LogDebug("Released lock for Order {OrderId}", message.OrderId);
        }
    }

    private async Task ProcessStockReservationAsync(OrderCreatedMessage message, MessageContext context)
    {
        var reservedItems = new List<ReservedStockItemMessage>();
        var failedItems = new List<FailedReservationItemMessage>();
        var reservationIds = new List<Guid>();

        try
        {
            // Process each item in the order
            foreach (var item in message.Items)
            {
                try
                {
                    var reservationResult = await ReserveStockForItemAsync(item, message, context);
                    if (reservationResult != null)
                    {
                        reservedItems.Add(reservationResult);
                        reservationIds.Add(reservationResult.ItemReservationId);
                    }
                    else
                    {
                        // Stock reservation failed for this item
                        failedItems.Add(new FailedReservationItemMessage
                        {
                            ProductId = item.ProductId,
                            ProductSku = item.ProductSku,
                            ProductName = item.ProductName,
                            RequestedQuantity = item.Quantity,
                            FailureReason = "Insufficient stock available",
                            OrderLineItemId = item.OrderLineItemId
                        });
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Error reserving stock for Product {ProductId} in Order {OrderId}",
                        item.ProductId, message.OrderId);

                    failedItems.Add(new FailedReservationItemMessage
                    {
                        ProductId = item.ProductId,
                        ProductSku = item.ProductSku,
                        ProductName = item.ProductName,
                        RequestedQuantity = item.Quantity,
                        FailureReason = ex.Message,
                        OrderLineItemId = item.OrderLineItemId
                    });
                }
            }

            // Check if all items were successfully reserved
            if (failedItems.Any())
            {
                // Some items failed - release any successful reservations and send failure message
                await ReleasePartialReservationsAsync(reservationIds);
                await PublishStockReservationFailedAsync(message, failedItems, reservedItems, context);
            }
            else
            {
                // All items successfully reserved - send success message
                await PublishStockReservedAsync(message, reservedItems, context);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Critical error during stock reservation for Order {OrderId}", message.OrderId);
            
            // Release any successful reservations
            if (reservationIds.Any())
            {
                await ReleasePartialReservationsAsync(reservationIds);
            }

            // Send failure message
            await PublishStockReservationFailedAsync(message, failedItems, reservedItems, context, ex.Message);
            throw;
        }
    }

    private async Task<ReservedStockItemMessage?> ReserveStockForItemAsync(
        OrderItemMessage item, 
        OrderCreatedMessage order, 
        MessageContext context)
    {
        Logger.LogDebug("Attempting to reserve {Quantity} units of Product {ProductId} for Order {OrderId}",
            item.Quantity, item.ProductId, order.OrderId);

        try
        {
            // First check if stock is available
            var isAvailable = await _stockService.IsAvailableAsync(
                item.ProductId, 
                item.Quantity, 
                item.PreferredWarehouseId ?? order.PreferredWarehouseId);

            if (!isAvailable)
            {
                Logger.LogWarning("Insufficient stock for Product {ProductId}, requested: {Quantity}",
                    item.ProductId, item.Quantity);
                return null;
            }

            // Create reservation request
            var reservationRequest = new ReserveStockRequestDto
            {
                ProductId = item.ProductId,
                WarehouseId = item.PreferredWarehouseId ?? order.PreferredWarehouseId ?? Guid.Empty,
                OrderId = order.OrderId,
                OrderLineItemId = item.OrderLineItemId,
                Quantity = item.Quantity,
                ExpirationMinutes = order.ReservationTimeoutMinutes,
                Reference = $"Order-{order.OrderId}",
                Reason = "Order stock reservation"
            };

            // If no specific warehouse is preferred, let the service choose the best one
            if (reservationRequest.WarehouseId == Guid.Empty)
            {
                // Get available warehouses for this product
                var stockLevel = await _stockService.GetStockLevelAsync(item.ProductId);
                if (stockLevel?.WarehouseStocks?.Any() == true)
                {
                    // Choose warehouse with highest available quantity
                    var bestWarehouse = stockLevel.WarehouseStocks
                        .Where(w => w.QuantityAvailable >= item.Quantity)
                        .OrderByDescending(w => w.QuantityAvailable)
                        .FirstOrDefault();

                    if (bestWarehouse != null)
                    {
                        reservationRequest.WarehouseId = bestWarehouse.WarehouseId;
                    }
                    else
                    {
                        Logger.LogWarning("No warehouse has sufficient stock for Product {ProductId}, requested: {Quantity}",
                            item.ProductId, item.Quantity);
                        return null;
                    }
                }
                else
                {
                    Logger.LogWarning("No stock found for Product {ProductId}", item.ProductId);
                    return null;
                }
            }

            // Reserve the stock
            var reservation = await _stockService.ReserveStockAsync(reservationRequest);

            Logger.LogDebug("Successfully reserved {Quantity} units of Product {ProductId} in Warehouse {WarehouseId}",
                item.Quantity, item.ProductId, reservation.WarehouseId);

            // Get updated stock level to calculate remaining quantity
            var updatedStockLevel = await _stockService.GetStockLevelAsync(item.ProductId);
            var warehouseStock = updatedStockLevel?.WarehouseStocks?
                .FirstOrDefault(w => w.WarehouseId == reservation.WarehouseId);

            return new ReservedStockItemMessage
            {
                ProductId = item.ProductId,
                ProductSku = item.ProductSku,
                ProductName = item.ProductName,
                ReservedQuantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                TotalValue = item.TotalPrice,
                WarehouseId = reservation.WarehouseId,
                WarehouseName = reservation.WarehouseName,
                RemainingQuantity = warehouseStock?.QuantityAvailable ?? 0,
                OrderLineItemId = item.OrderLineItemId,
                ItemReservationId = reservation.Id
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error reserving stock for Product {ProductId}: {Error}",
                item.ProductId, ex.Message);
            throw;
        }
    }

    private async Task ReleasePartialReservationsAsync(List<Guid> reservationIds)
    {
        Logger.LogWarning("Releasing {Count} partial reservations due to failed stock reservation",
            reservationIds.Count);

        foreach (var reservationId in reservationIds)
        {
            try
            {
                await _stockService.ReleaseReservationAsync(new ReleaseStockRequestDto
                {
                    ReservationId = reservationId,
                    Reason = "Partial reservation rollback due to insufficient stock"
                });
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error releasing reservation {ReservationId}: {Error}",
                    reservationId, ex.Message);
            }
        }
    }

    private async Task PublishStockReservedAsync(
        OrderCreatedMessage order, 
        List<ReservedStockItemMessage> reservedItems, 
        MessageContext context)
    {
        var reservationId = Guid.NewGuid();
        var totalValue = reservedItems.Sum(x => x.TotalValue);
        var warehouseIds = reservedItems.Select(x => x.WarehouseId).Distinct().ToList();

        var stockReservedMessage = new StockReservedMessage
        {
            OrderId = order.OrderId,
            CustomerId = order.CustomerId,
            ReservationId = reservationId,
            ReservedItems = reservedItems,
            ReservationExpiresAt = DateTime.UtcNow.AddMinutes(order.ReservationTimeoutMinutes),
            TotalReservedValue = totalValue,
            WarehouseIds = warehouseIds,
            CorrelationId = context.CorrelationId
        };

        var messageProperties = new MessageProperties
        {
            CorrelationId = context.CorrelationId,
            Headers = new Dictionary<string, object>
            {
                ["x-source-service"] = "StockService",
                ["x-event-type"] = "StockReserved",
                ["x-order-id"] = order.OrderId.ToString(),
                ["x-customer-id"] = order.CustomerId.ToString(),
                ["x-reservation-id"] = reservationId.ToString(),
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            }
        };

        await _messageBus.PublishAsync(
            stockReservedMessage,
            ECommerceTopology.EventsExchange,
            ECommerceTopology.StockReservedRoutingKey,
            messageProperties);

        Logger.LogInformation("Published StockReserved event for Order {OrderId} with {ItemCount} items, total value: {TotalValue:C}",
            order.OrderId, reservedItems.Count, totalValue);

        // Publish monitoring events for each successfully reserved item
        foreach (var reservedItem in reservedItems)
        {
            await PublishStockReservedMonitoringAsync(order, reservedItem, context);
        }
    }

    private async Task PublishStockReservationFailedAsync(
        OrderCreatedMessage order,
        List<FailedReservationItemMessage> failedItems,
        List<ReservedStockItemMessage> partiallyReservedItems,
        MessageContext context,
        string? additionalReason = null)
    {
        var failureReason = additionalReason ?? "One or more items could not be reserved due to insufficient stock";

        var stockReservationFailedMessage = new StockReservationFailedMessage
        {
            OrderId = order.OrderId,
            CustomerId = order.CustomerId,
            FailureReason = failureReason,
            FailedItems = failedItems,
            PartiallyReservedItems = partiallyReservedItems,
            CorrelationId = context.CorrelationId
        };

        var messageProperties = new MessageProperties
        {
            CorrelationId = context.CorrelationId,
            Headers = new Dictionary<string, object>
            {
                ["x-source-service"] = "StockService",
                ["x-event-type"] = "StockReservationFailed",
                ["x-order-id"] = order.OrderId.ToString(),
                ["x-customer-id"] = order.CustomerId.ToString(),
                ["x-failure-reason"] = failureReason,
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            }
        };

        await _messageBus.PublishAsync(
            stockReservationFailedMessage,
            ECommerceTopology.EventsExchange,
            ECommerceTopology.StockFailedRoutingKey,
            messageProperties);

        Logger.LogWarning("Published StockReservationFailed event for Order {OrderId} with {FailedCount} failed items",
            order.OrderId, failedItems.Count);

        // Publish monitoring events for each failed item
        foreach (var failedItem in failedItems)
        {
            await PublishStockReservationFailedMonitoringAsync(order, failedItem, context);
        }
    }

    /// <summary>
    /// Publishes monitoring event when stock is successfully reserved
    /// </summary>
    private async Task PublishStockReservedMonitoringAsync(
        OrderCreatedMessage order,
        ReservedStockItemMessage reservedItem,
        MessageContext context)
    {
        try
        {
            // Get current stock level for monitoring data
            var stockLevel = await _stockService.GetStockLevelAsync(reservedItem.ProductId);
            var warehouseStock = stockLevel?.WarehouseStocks?.FirstOrDefault(w => w.WarehouseId == reservedItem.WarehouseId);

            var monitoringMessage = new StockReservedMonitoringMessage
            {
                OrderId = order.OrderId,
                ProductId = reservedItem.ProductId,
                ProductSku = reservedItem.ProductSku,
                Quantity = reservedItem.ReservedQuantity,
                WarehouseId = reservedItem.WarehouseId,
                WarehouseName = reservedItem.WarehouseName,
                RemainingQuantity = reservedItem.RemainingQuantity,
                TotalValue = reservedItem.TotalValue,
                ReservationId = reservedItem.ItemReservationId,
                ExpiresAt = DateTime.UtcNow.AddMinutes(order.ReservationTimeoutMinutes),
                CorrelationId = context.CorrelationId,
                StockData = new StockDataMonitoring
                {
                    TotalAvailableQuantity = stockLevel?.TotalAvailableQuantity ?? 0,
                    TotalReservedQuantity = stockLevel?.TotalReservedQuantity ?? 0,
                    TotalOnHandQuantity = stockLevel?.TotalOnHandQuantity ?? 0,
                    LowStockThreshold = stockLevel?.LowStockThreshold ?? 0,
                    WarehouseStocks = stockLevel?.WarehouseStocks?.Select(ws => new WarehouseStockMonitoring
                    {
                        WarehouseId = ws.WarehouseId,
                        WarehouseName = ws.WarehouseName,
                        AvailableQuantity = ws.QuantityAvailable,
                        ReservedQuantity = ws.QuantityReserved,
                        OnHandQuantity = ws.QuantityOnHand
                    }).ToList() ?? new List<WarehouseStockMonitoring>()
                },
                Metadata = new Dictionary<string, object>
                {
                    ["event_type"] = "stock_reserved",
                    ["order_id"] = order.OrderId.ToString(),
                    ["product_sku"] = reservedItem.ProductSku,
                    ["warehouse_name"] = reservedItem.WarehouseName,
                    ["is_low_stock"] = (stockLevel?.TotalAvailableQuantity ?? 0) <= (stockLevel?.LowStockThreshold ?? 0)
                }
            };

            var messageProperties = new MessageProperties
            {
                CorrelationId = context.CorrelationId,
                Headers = new Dictionary<string, object>
                {
                    ["x-source-service"] = "StockService",
                    ["x-event-type"] = "StockReserved",
                    ["x-order-id"] = order.OrderId.ToString(),
                    ["x-product-id"] = reservedItem.ProductId.ToString(),
                    ["x-product-sku"] = reservedItem.ProductSku,
                    ["x-warehouse-id"] = reservedItem.WarehouseId.ToString(),
                    ["x-published-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await _messageBus.PublishAsync(
                monitoringMessage,
                MonitoringExchange,
                StockReservedRoutingKey,
                messageProperties);

            Logger.LogDebug("Published stock reserved monitoring event for Order {OrderId}, Product {ProductSku}",
                order.OrderId, reservedItem.ProductSku);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to publish stock reserved monitoring event for Order {OrderId}, Product {ProductId}",
                order.OrderId, reservedItem.ProductId);
            // Don't throw - monitoring failures shouldn't break the main flow
        }
    }

    /// <summary>
    /// Publishes monitoring event when stock reservation fails
    /// </summary>
    private async Task PublishStockReservationFailedMonitoringAsync(
        OrderCreatedMessage order,
        FailedReservationItemMessage failedItem,
        MessageContext context)
    {
        try
        {
            // Get current stock level for monitoring data
            var stockLevel = await _stockService.GetStockLevelAsync(failedItem.ProductId);

            var monitoringMessage = new StockReservationFailedMonitoringMessage
            {
                OrderId = order.OrderId,
                ProductId = failedItem.ProductId,
                ProductSku = failedItem.ProductSku,
                RequestedQuantity = failedItem.RequestedQuantity,
                AvailableQuantity = failedItem.AvailableQuantity,
                FailureReason = failedItem.FailureReason,
                CorrelationId = context.CorrelationId,
                StockData = new StockDataMonitoring
                {
                    TotalAvailableQuantity = stockLevel?.TotalAvailableQuantity ?? 0,
                    TotalReservedQuantity = stockLevel?.TotalReservedQuantity ?? 0,
                    TotalOnHandQuantity = stockLevel?.TotalOnHandQuantity ?? 0,
                    LowStockThreshold = stockLevel?.LowStockThreshold ?? 0,
                    WarehouseStocks = stockLevel?.WarehouseStocks?.Select(ws => new WarehouseStockMonitoring
                    {
                        WarehouseId = ws.WarehouseId,
                        WarehouseName = ws.WarehouseName,
                        AvailableQuantity = ws.QuantityAvailable,
                        ReservedQuantity = ws.QuantityReserved,
                        OnHandQuantity = ws.QuantityOnHand
                    }).ToList() ?? new List<WarehouseStockMonitoring>()
                },
                Metadata = new Dictionary<string, object>
                {
                    ["event_type"] = "stock_reservation_failed",
                    ["order_id"] = order.OrderId.ToString(),
                    ["product_sku"] = failedItem.ProductSku,
                    ["failure_reason"] = failedItem.FailureReason,
                    ["shortage_amount"] = Math.Max(0, failedItem.RequestedQuantity - failedItem.AvailableQuantity),
                    ["is_low_stock"] = (stockLevel?.TotalAvailableQuantity ?? 0) <= (stockLevel?.LowStockThreshold ?? 0)
                }
            };

            var messageProperties = new MessageProperties
            {
                CorrelationId = context.CorrelationId,
                Headers = new Dictionary<string, object>
                {
                    ["x-source-service"] = "StockService",
                    ["x-event-type"] = "StockReservationFailed",
                    ["x-order-id"] = order.OrderId.ToString(),
                    ["x-product-id"] = failedItem.ProductId.ToString(),
                    ["x-product-sku"] = failedItem.ProductSku,
                    ["x-failure-reason"] = failedItem.FailureReason,
                    ["x-published-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await _messageBus.PublishAsync(
                monitoringMessage,
                MonitoringExchange,
                StockReservationFailedRoutingKey,
                messageProperties);

            Logger.LogDebug("Published stock reservation failed monitoring event for Order {OrderId}, Product {ProductSku}",
                order.OrderId, failedItem.ProductSku);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to publish stock reservation failed monitoring event for Order {OrderId}, Product {ProductId}",
                order.OrderId, failedItem.ProductId);
            // Don't throw - monitoring failures shouldn't break the main flow
        }
    }

    protected override async Task OnErrorAsync(OrderCreatedMessage message, MessageContext context, Exception exception)
    {
        Logger.LogError(exception, "Error processing OrderCreated event for Order {OrderId}: {Error}",
            message.OrderId, exception.Message);

        // Publish a generic failure message if we haven't already
        try
        {
            var failureMessage = new StockReservationFailedMessage
            {
                OrderId = message.OrderId,
                CustomerId = message.CustomerId,
                FailureReason = $"Stock reservation processing error: {exception.Message}",
                FailedItems = message.Items.Select(item => new FailedReservationItemMessage
                {
                    ProductId = item.ProductId,
                    ProductSku = item.ProductSku,
                    ProductName = item.ProductName,
                    RequestedQuantity = item.Quantity,
                    FailureReason = "Processing error",
                    OrderLineItemId = item.OrderLineItemId
                }).ToList(),
                CorrelationId = context.CorrelationId
            };

            await _messageBus.PublishAsync(
                failureMessage,
                ECommerceTopology.EventsExchange,
                ECommerceTopology.StockFailedRoutingKey);
        }
        catch (Exception publishEx)
        {
            Logger.LogError(publishEx, "Failed to publish error message for Order {OrderId}", message.OrderId);
        }
    }
}