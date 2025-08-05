using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;
using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.StockService.Infrastructure.Messaging.Messages;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.Messaging.Handlers;

/// <summary>
/// Handles CheckStockAvailabilityMessage from Order Service
/// Checks stock availability and responds with confirmation or failure
/// </summary>
public class StockAvailabilityCheckEventHandler : EventHandlerBase<CheckStockAvailabilityMessage>
{
    private readonly IStockService _stockService;
    private readonly IMessageBus _messageBus;
    private readonly HashSet<string> _processedMessages;
    private readonly object _lockObject = new();

    public StockAvailabilityCheckEventHandler(
        IStockService stockService,
        IMessageBus messageBus,
        ILogger<StockAvailabilityCheckEventHandler> logger) : base(logger)
    {
        _stockService = stockService ?? throw new ArgumentNullException(nameof(stockService));
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _processedMessages = new HashSet<string>();
    }

    protected override async Task ValidateMessageAsync(CheckStockAvailabilityMessage message, MessageContext context)
    {
        if (message.OrderId == Guid.Empty)
            throw new ArgumentException("OrderId cannot be empty", nameof(message));

        if (message.Items == null || !message.Items.Any())
            throw new ArgumentException("Check must contain at least one item", nameof(message));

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

    protected override async Task HandleEventAsync(CheckStockAvailabilityMessage message, MessageContext context)
    {
        Logger.LogInformation("Processing stock availability check for Order {OrderId} with {ItemCount} items",
            message.OrderId, message.Items.Count);

        try
        {
            await ProcessStockAvailabilityCheckAsync(message, context);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error processing stock availability check for Order {OrderId}: {Error}",
                message.OrderId, ex.Message);
            
            // Send failure message
            await PublishStockAvailabilityFailedAsync(message, ex.Message, context);
            throw;
        }
    }

    private async Task ProcessStockAvailabilityCheckAsync(CheckStockAvailabilityMessage message, MessageContext context)
    {
        var availableItems = new List<StockCheckResultMessage>();
        var shortageItems = new List<StockShortageItemMessage>();
        var allItemsAvailable = true;

        // Check availability for each item
        foreach (var item in message.Items)
        {
            try
            {
                var availabilityResult = await CheckItemAvailabilityAsync(item);
                
                if (availabilityResult.IsAvailable)
                {
                    availableItems.Add(availabilityResult);
                }
                else
                {
                    allItemsAvailable = false;
                    shortageItems.Add(new StockShortageItemMessage
                    {
                        ProductId = item.ProductId,
                        ProductSku = item.ProductSku,
                        RequestedQuantity = item.RequestedQuantity,
                        AvailableQuantity = availabilityResult.AvailableQuantity,
                        ShortageQuantity = item.RequestedQuantity - availabilityResult.AvailableQuantity
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error checking availability for Product {ProductId} in Order {OrderId}",
                    item.ProductId, message.OrderId);

                allItemsAvailable = false;
                shortageItems.Add(new StockShortageItemMessage
                {
                    ProductId = item.ProductId,
                    ProductSku = item.ProductSku,
                    RequestedQuantity = item.RequestedQuantity,
                    AvailableQuantity = 0,
                    ShortageQuantity = item.RequestedQuantity
                });
            }
        }

        // Send appropriate response based on availability
        if (allItemsAvailable)
        {
            await PublishStockAvailabilityConfirmedAsync(message, availableItems, context);
        }
        else
        {
            await PublishStockAvailabilityFailedAsync(message, shortageItems, availableItems, context);
        }
    }

    private async Task<StockCheckResultMessage> CheckItemAvailabilityAsync(StockCheckItemMessage item)
    {
        Logger.LogDebug("Checking availability for {Quantity} units of Product {ProductId}",
            item.RequestedQuantity, item.ProductId);

        // Get stock level for the product
        var stockLevel = await _stockService.GetStockLevelAsync(item.ProductId);
        
        if (stockLevel == null)
        {
            Logger.LogWarning("No stock found for Product {ProductId}", item.ProductId);
            return new StockCheckResultMessage
            {
                ProductId = item.ProductId,
                ProductSku = item.ProductSku,
                RequestedQuantity = item.RequestedQuantity,
                AvailableQuantity = 0,
                IsAvailable = false,
                WarehouseId = item.WarehouseId
            };
        }

        var totalAvailable = stockLevel.TotalAvailableQuantity;
        var isAvailable = totalAvailable >= item.RequestedQuantity;

        // If warehouse is specified, check specific warehouse availability
        if (item.WarehouseId.HasValue)
        {
            var warehouseStock = stockLevel.WarehouseStocks?
                .FirstOrDefault(w => w.WarehouseId == item.WarehouseId.Value);
            
            if (warehouseStock != null)
            {
                totalAvailable = warehouseStock.QuantityAvailable;
                isAvailable = totalAvailable >= item.RequestedQuantity;
            }
            else
            {
                Logger.LogWarning("Warehouse {WarehouseId} not found for Product {ProductId}", 
                    item.WarehouseId, item.ProductId);
                totalAvailable = 0;
                isAvailable = false;
            }
        }

        Logger.LogDebug("Product {ProductId} availability check: Requested={RequestedQuantity}, Available={AvailableQuantity}, Result={IsAvailable}",
            item.ProductId, item.RequestedQuantity, totalAvailable, isAvailable);

        return new StockCheckResultMessage
        {
            ProductId = item.ProductId,
            ProductSku = item.ProductSku,
            RequestedQuantity = item.RequestedQuantity,
            AvailableQuantity = totalAvailable,
            IsAvailable = isAvailable,
            WarehouseId = item.WarehouseId
        };
    }

    private async Task PublishStockAvailabilityConfirmedAsync(
        CheckStockAvailabilityMessage message,
        List<StockCheckResultMessage> availableItems,
        MessageContext context)
    {
        var confirmationMessage = new StockAvailabilityConfirmedMessage
        {
            OrderId = message.OrderId,
            OrderNumber = message.OrderNumber,
            CorrelationId = context.CorrelationId ?? Guid.NewGuid().ToString(),
            AvailableItems = availableItems,
            AllItemsAvailable = true,
            Timestamp = DateTime.UtcNow
        };

        var messageProperties = new MessageProperties
        {
            CorrelationId = confirmationMessage.CorrelationId,
            Headers = new Dictionary<string, object>
            {
                ["x-source-service"] = "StockService",
                ["x-event-type"] = "StockAvailabilityConfirmed",
                ["x-order-id"] = message.OrderId.ToString(),
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            }
        };

        await _messageBus.PublishAsync(
            confirmationMessage,
            ECommerceTopology.EventsExchange,
            "stock.availability.confirmed",
            messageProperties);

        Logger.LogInformation("Published StockAvailabilityConfirmed event for Order {OrderId} with {ItemCount} available items",
            message.OrderId, availableItems.Count);
    }

    private async Task PublishStockAvailabilityFailedAsync(
        CheckStockAvailabilityMessage message,
        List<StockShortageItemMessage> shortageItems,
        List<StockCheckResultMessage> availableItems,
        MessageContext context)
    {
        var failureReason = $"Insufficient stock for {shortageItems.Count} items";

        var failureMessage = new StockAvailabilityFailedMessage
        {
            OrderId = message.OrderId,
            OrderNumber = message.OrderNumber,
            CorrelationId = context.CorrelationId ?? Guid.NewGuid().ToString(),
            Reason = failureReason,
            Shortages = shortageItems,
            AvailableItems = availableItems,
            Timestamp = DateTime.UtcNow
        };

        var messageProperties = new MessageProperties
        {
            CorrelationId = failureMessage.CorrelationId,
            Headers = new Dictionary<string, object>
            {
                ["x-source-service"] = "StockService",
                ["x-event-type"] = "StockAvailabilityFailed",
                ["x-order-id"] = message.OrderId.ToString(),
                ["x-failure-reason"] = failureReason,
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            }
        };

        await _messageBus.PublishAsync(
            failureMessage,
            ECommerceTopology.EventsExchange,
            "stock.availability.failed",
            messageProperties);

        Logger.LogWarning("Published StockAvailabilityFailed event for Order {OrderId} with {ShortageCount} insufficient items",
            message.OrderId, shortageItems.Count);
    }

    private async Task PublishStockAvailabilityFailedAsync(
        CheckStockAvailabilityMessage message,
        string errorMessage,
        MessageContext context)
    {
        var failureMessage = new StockAvailabilityFailedMessage
        {
            OrderId = message.OrderId,
            OrderNumber = message.OrderNumber,
            CorrelationId = context.CorrelationId ?? Guid.NewGuid().ToString(),
            Reason = $"Stock availability check failed: {errorMessage}",
            Shortages = message.Items.Select(item => new StockShortageItemMessage
            {
                ProductId = item.ProductId,
                ProductSku = item.ProductSku,
                RequestedQuantity = item.RequestedQuantity,
                AvailableQuantity = 0,
                ShortageQuantity = item.RequestedQuantity
            }).ToList(),
            AvailableItems = new List<StockCheckResultMessage>(),
            Timestamp = DateTime.UtcNow
        };

        var messageProperties = new MessageProperties
        {
            CorrelationId = failureMessage.CorrelationId,
            Headers = new Dictionary<string, object>
            {
                ["x-source-service"] = "StockService",
                ["x-event-type"] = "StockAvailabilityFailed",
                ["x-order-id"] = message.OrderId.ToString(),
                ["x-failure-reason"] = errorMessage,
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            }
        };

        await _messageBus.PublishAsync(
            failureMessage,
            ECommerceTopology.EventsExchange,
            "stock.availability.failed",
            messageProperties);

        Logger.LogError("Published StockAvailabilityFailed event for Order {OrderId} due to processing error: {Error}",
            message.OrderId, errorMessage);
    }

    protected override async Task OnErrorAsync(CheckStockAvailabilityMessage message, MessageContext context, Exception exception)
    {
        Logger.LogError(exception, "Error processing CheckStockAvailability event for Order {OrderId}: {Error}",
            message.OrderId, exception.Message);

        // Publish failure message
        try
        {
            await PublishStockAvailabilityFailedAsync(message, exception.Message, context);
        }
        catch (Exception publishEx)
        {
            Logger.LogError(publishEx, "Failed to publish error message for Order {OrderId}", message.OrderId);
        }
    }
}

// Message classes for StockService
public class CheckStockAvailabilityMessage
{
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public List<StockCheckItemMessage> Items { get; set; } = new();
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(5);
}

public class StockCheckItemMessage
{
    public Guid ProductId { get; set; }
    public string? ProductSku { get; set; }
    public int RequestedQuantity { get; set; }
    public Guid? WarehouseId { get; set; }
}

public class StockAvailabilityConfirmedMessage
{
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public List<StockCheckResultMessage> AvailableItems { get; set; } = new();
    public bool AllItemsAvailable { get; set; }
}

public class StockAvailabilityFailedMessage
{
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public List<StockShortageItemMessage> Shortages { get; set; } = new();
    public List<StockCheckResultMessage> AvailableItems { get; set; } = new();
}

public class StockCheckResultMessage
{
    public Guid ProductId { get; set; }
    public string? ProductSku { get; set; }
    public int RequestedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public bool IsAvailable => AvailableQuantity >= RequestedQuantity;
    public Guid? WarehouseId { get; set; }
}

public class StockShortageItemMessage
{
    public Guid ProductId { get; set; }
    public string? ProductSku { get; set; }
    public int RequestedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public int ShortageQuantity { get; set; }
}