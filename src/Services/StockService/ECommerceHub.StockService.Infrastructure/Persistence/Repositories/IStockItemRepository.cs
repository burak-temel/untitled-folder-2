using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.Shared.Infrastructure.Persistence;

namespace ECommerceHub.StockService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository interface for StockItem entity operations with optimistic concurrency support
/// </summary>
public interface IStockItemRepository : IRepository<StockItem>
{
    /// <summary>
    /// Gets stock item by product and warehouse with retry logic for concurrency
    /// </summary>
    Task<StockItem?> GetByProductAndWarehouseAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all stock items for a product across all warehouses
    /// </summary>
    Task<IReadOnlyList<StockItem>> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all stock items in a specific warehouse
    /// </summary>
    Task<IReadOnlyList<StockItem>> GetByWarehouseIdAsync(Guid warehouseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets stock items below reorder level
    /// </summary>
    Task<IReadOnlyList<StockItem>> GetItemsBelowReorderLevelAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets stock items expiring soon
    /// </summary>
    Task<IReadOnlyList<StockItem>> GetItemsExpiringSoonAsync(int daysThreshold = 30, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets expired stock items
    /// </summary>
    Task<IReadOnlyList<StockItem>> GetExpiredItemsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reserves stock with optimistic concurrency control
    /// </summary>
    Task<bool> ReserveStockAsync(Guid productId, Guid warehouseId, int quantity, string? referenceId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases stock reservation with optimistic concurrency control
    /// </summary>
    Task<bool> ReleaseReservationAsync(Guid productId, Guid warehouseId, int quantity, string? referenceId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms sale of reserved stock
    /// </summary>
    Task<bool> ConfirmSaleAsync(Guid productId, Guid warehouseId, int quantity, string? referenceId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adjusts stock levels with audit trail
    /// </summary>
    Task<bool> AdjustStockAsync(Guid productId, Guid warehouseId, int newQuantity, string? referenceId = null, string? reason = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets total available quantity for a product across all warehouses
    /// </summary>
    Task<int> GetTotalAvailableQuantityAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets stock availability summary for multiple products
    /// </summary>
    Task<IReadOnlyList<StockAvailabilitySummary>> GetStockAvailabilityAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default);
}

/// <summary>
/// Stock availability summary
/// </summary>
public class StockAvailabilitySummary
{
    public Guid ProductId { get; set; }
    public int TotalAvailable { get; set; }
    public int TotalReserved { get; set; }
    public int WarehouseCount { get; set; }
    public bool IsBelowReorderLevel { get; set; }
    public bool HasExpiredStock { get; set; }
}