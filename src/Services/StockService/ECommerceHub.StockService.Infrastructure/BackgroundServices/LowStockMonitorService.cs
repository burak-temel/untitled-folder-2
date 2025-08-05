using ECommerceHub.StockService.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that monitors stock levels and sends alerts for low stock items
/// </summary>
public class LowStockMonitorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<LowStockMonitorService> _logger;
    private readonly TimeSpan _monitorInterval = TimeSpan.FromMinutes(30); // Check every 30 minutes
    private readonly HashSet<Guid> _alertedItems = new(); // Track items we've already alerted for

    public LowStockMonitorService(IServiceProvider serviceProvider, ILogger<LowStockMonitorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Low stock monitor service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await MonitorLowStockAsync(stoppingToken);
                await Task.Delay(_monitorInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during low stock monitoring");
                
                // Wait a bit before retrying to avoid tight loop in case of persistent errors
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        _logger.LogInformation("Low stock monitor service stopped");
    }

    private async Task MonitorLowStockAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var stockService = scope.ServiceProvider.GetRequiredService<IStockService>();

        _logger.LogDebug("Starting low stock monitoring task");

        var lowStockItems = await stockService.GetLowStockItemsAsync(cancellationToken: cancellationToken);
        var newLowStockItems = new List<Guid>();

        foreach (var stockItem in lowStockItems)
        {
            var itemKey = GenerateItemKey(stockItem.ProductId, stockItem.WarehouseId);
            
            if (!_alertedItems.Contains(itemKey))
            {
                _alertedItems.Add(itemKey);
                newLowStockItems.Add(itemKey);

                _logger.LogWarning(
                    "Low stock alert: Product {ProductName} (SKU: {ProductSKU}) in warehouse {WarehouseName} has {AvailableQuantity} units (reorder level: {ReorderLevel})",
                    stockItem.ProductName,
                    stockItem.ProductSKU,
                    stockItem.WarehouseName,
                    stockItem.QuantityAvailable,
                    stockItem.ReorderLevel);

                // Here you could publish a low stock event to a message bus
                // await _messageBus.PublishAsync(new LowStockAlert { ... }, cancellationToken);
            }
        }

        // Remove items from the alerted set if they're no longer low stock
        var currentLowStockKeys = lowStockItems.Select(item => GenerateItemKey(item.ProductId, item.WarehouseId)).ToHashSet();
        var itemsToRemove = _alertedItems.Where(key => !currentLowStockKeys.Contains(key)).ToList();
        
        foreach (var key in itemsToRemove)
        {
            _alertedItems.Remove(key);
            _logger.LogInformation("Stock level restored for item {ItemKey}", key);
        }

        if (newLowStockItems.Any())
        {
            _logger.LogInformation("Found {NewLowStockCount} new low stock items", newLowStockItems.Count);
        }
        else if (lowStockItems.Any())
        {
            _logger.LogDebug("Monitoring {LowStockCount} existing low stock items", lowStockItems.Count);
        }
        else
        {
            _logger.LogDebug("No low stock items found");
        }
    }

    private static Guid GenerateItemKey(Guid productId, Guid warehouseId)
    {
        // Create a deterministic GUID from product and warehouse IDs
        var combined = $"{productId}:{warehouseId}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(combined);
        var hash = System.Security.Cryptography.MD5.HashData(bytes);
        return new Guid(hash);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Low stock monitor service is stopping");
        await base.StopAsync(cancellationToken);
    }
}