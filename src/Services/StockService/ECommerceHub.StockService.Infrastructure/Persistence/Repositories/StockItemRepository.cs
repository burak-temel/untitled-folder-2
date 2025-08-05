using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for StockItem entity with optimistic concurrency support
/// </summary>
public class StockItemRepository : Repository<StockItem>, IStockItemRepository
{
    private readonly StockDbContext _stockDbContext;
    private const int MaxRetryAttempts = 3;

    public StockItemRepository(StockDbContext context, ILogger<Repository<StockItem>> logger)
        : base(context, logger)
    {
        _stockDbContext = context;
    }

    public async Task<StockItem?> GetByProductAndWarehouseAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting stock item for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);
        
        return await _stockDbContext.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .FirstOrDefaultAsync(si => si.ProductId == productId && si.WarehouseId == warehouseId, cancellationToken);
    }

    public async Task<IReadOnlyList<StockItem>> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting stock items for product {ProductId}", productId);
        
        return await _stockDbContext.StockItems
            .Include(si => si.Warehouse)
            .Where(si => si.ProductId == productId)
            .OrderBy(si => si.Warehouse.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockItem>> GetByWarehouseIdAsync(Guid warehouseId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting stock items for warehouse {WarehouseId}", warehouseId);
        
        return await _stockDbContext.StockItems
            .Include(si => si.Product)
            .Where(si => si.WarehouseId == warehouseId)
            .OrderBy(si => si.Product.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockItem>> GetItemsBelowReorderLevelAsync(CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting stock items below reorder level");
        
        return await _stockDbContext.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .Where(si => si.QuantityAvailable <= si.ReorderLevel && si.ReorderLevel > 0)
            .OrderBy(si => si.QuantityAvailable)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockItem>> GetItemsExpiringSoonAsync(int daysThreshold = 30, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting stock items expiring within {DaysThreshold} days", daysThreshold);
        
        var thresholdDate = DateTime.UtcNow.AddDays(daysThreshold);
        
        return await _stockDbContext.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .Where(si => si.ExpiryDate.HasValue && 
                        si.ExpiryDate.Value <= thresholdDate && 
                        si.ExpiryDate.Value > DateTime.UtcNow &&
                        si.QuantityAvailable > 0)
            .OrderBy(si => si.ExpiryDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockItem>> GetExpiredItemsAsync(CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting expired stock items");
        
        return await _stockDbContext.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .Where(si => si.ExpiryDate.HasValue && 
                        si.ExpiryDate.Value <= DateTime.UtcNow &&
                        si.QuantityAvailable > 0)
            .OrderBy(si => si.ExpiryDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ReserveStockAsync(Guid productId, Guid warehouseId, int quantity, string? referenceId = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Reserving {Quantity} units of product {ProductId} in warehouse {WarehouseId}", quantity, productId, warehouseId);
        
        return await ExecuteWithRetryAsync(async () =>
        {
            var stockItem = await GetByProductAndWarehouseAsync(productId, warehouseId, cancellationToken);
            if (stockItem == null)
            {
                Logger.LogWarning("Stock item not found for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);
                return false;
            }

            if (stockItem.QuantityAvailable < quantity)
            {
                Logger.LogWarning("Insufficient stock to reserve. Available: {Available}, Requested: {Requested}", 
                    stockItem.QuantityAvailable, quantity);
                return false;
            }

            stockItem.ReserveStock(quantity, referenceId);
            await _stockDbContext.SaveChangesAsync(cancellationToken);
            
            Logger.LogInformation("Successfully reserved {Quantity} units of product {ProductId}", quantity, productId);
            return true;
        }, cancellationToken);
    }

    public async Task<bool> ReleaseReservationAsync(Guid productId, Guid warehouseId, int quantity, string? referenceId = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Releasing reservation of {Quantity} units of product {ProductId} in warehouse {WarehouseId}", quantity, productId, warehouseId);
        
        return await ExecuteWithRetryAsync(async () =>
        {
            var stockItem = await GetByProductAndWarehouseAsync(productId, warehouseId, cancellationToken);
            if (stockItem == null)
            {
                Logger.LogWarning("Stock item not found for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);
                return false;
            }

            if (stockItem.QuantityReserved < quantity)
            {
                Logger.LogWarning("Cannot release more than reserved. Reserved: {Reserved}, Requested: {Requested}", 
                    stockItem.QuantityReserved, quantity);
                return false;
            }

            stockItem.ReleaseReservation(quantity, referenceId);
            await _stockDbContext.SaveChangesAsync(cancellationToken);
            
            Logger.LogInformation("Successfully released reservation of {Quantity} units of product {ProductId}", quantity, productId);
            return true;
        }, cancellationToken);
    }

    public async Task<bool> ConfirmSaleAsync(Guid productId, Guid warehouseId, int quantity, string? referenceId = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Confirming sale of {Quantity} units of product {ProductId} in warehouse {WarehouseId}", quantity, productId, warehouseId);
        
        return await ExecuteWithRetryAsync(async () =>
        {
            var stockItem = await GetByProductAndWarehouseAsync(productId, warehouseId, cancellationToken);
            if (stockItem == null)
            {
                Logger.LogWarning("Stock item not found for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);
                return false;
            }

            if (stockItem.QuantityReserved < quantity)
            {
                Logger.LogWarning("Cannot confirm sale of more than reserved. Reserved: {Reserved}, Requested: {Requested}", 
                    stockItem.QuantityReserved, quantity);
                return false;
            }

            stockItem.ConfirmSale(quantity, referenceId);
            await _stockDbContext.SaveChangesAsync(cancellationToken);
            
            Logger.LogInformation("Successfully confirmed sale of {Quantity} units of product {ProductId}", quantity, productId);
            return true;
        }, cancellationToken);
    }

    public async Task<bool> AdjustStockAsync(Guid productId, Guid warehouseId, int newQuantity, string? referenceId = null, string? reason = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Adjusting stock for product {ProductId} in warehouse {WarehouseId} to {NewQuantity}", productId, warehouseId, newQuantity);
        
        return await ExecuteWithRetryAsync(async () =>
        {
            var stockItem = await GetByProductAndWarehouseAsync(productId, warehouseId, cancellationToken);
            if (stockItem == null)
            {
                Logger.LogWarning("Stock item not found for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);
                return false;
            }

            var oldQuantity = stockItem.QuantityAvailable;
            stockItem.AdjustStock(newQuantity, referenceId, reason);
            await _stockDbContext.SaveChangesAsync(cancellationToken);
            
            Logger.LogInformation("Successfully adjusted stock for product {ProductId} from {OldQuantity} to {NewQuantity}", 
                productId, oldQuantity, newQuantity);
            return true;
        }, cancellationToken);
    }

    public async Task<int> GetTotalAvailableQuantityAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting total available quantity for product {ProductId}", productId);
        
        return await _stockDbContext.StockItems
            .Where(si => si.ProductId == productId)
            .SumAsync(si => si.QuantityAvailable, cancellationToken);
    }

    public async Task<IReadOnlyList<StockAvailabilitySummary>> GetStockAvailabilityAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default)
    {
        var productIdList = productIds.ToList();
        Logger.LogDebug("Getting stock availability for {Count} products", productIdList.Count);
        
        var stockItems = await _stockDbContext.StockItems
            .Include(si => si.Product)
            .Where(si => productIdList.Contains(si.ProductId))
            .ToListAsync(cancellationToken);

        var results = stockItems
            .GroupBy(si => si.ProductId)
            .Select(g => new StockAvailabilitySummary
            {
                ProductId = g.Key,
                TotalAvailable = g.Sum(si => si.QuantityAvailable),
                TotalReserved = g.Sum(si => si.QuantityReserved),
                WarehouseCount = g.Count(),
                IsBelowReorderLevel = g.Any(si => si.IsBelowReorderLevel()),
                HasExpiredStock = g.Any(si => si.IsExpired())
            })
            .ToList();

        return results;
    }

    private async Task<bool> ExecuteWithRetryAsync(Func<Task<bool>> operation, CancellationToken cancellationToken)
    {
        for (int attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                Logger.LogWarning("Concurrency conflict on attempt {Attempt} of {MaxAttempts}: {Message}", 
                    attempt, MaxRetryAttempts, ex.Message);
                
                if (attempt == MaxRetryAttempts)
                {
                    Logger.LogError("Max retry attempts reached for stock operation");
                    throw;
                }

                // Refresh entity state before retry
                foreach (var entry in ex.Entries)
                {
                    await entry.ReloadAsync(cancellationToken);
                }

                // Small delay before retry
                await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt), cancellationToken);
            }
        }

        return false;
    }
}