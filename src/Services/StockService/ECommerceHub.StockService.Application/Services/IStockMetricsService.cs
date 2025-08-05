using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;

namespace ECommerceHub.StockService.Application.Interfaces;

/// <summary>
/// Service for recording business metrics related to stock operations
/// </summary>
public interface IStockMetricsService
{
    /// <summary>
    /// Records when stock is reserved
    /// </summary>
    void RecordStockReservation(bool successful, int itemCount, int totalQuantity);
    
    /// <summary>
    /// Records when stock is released
    /// </summary>
    void RecordStockRelease(bool successful, int itemCount, int totalQuantity);
    
    /// <summary>
    /// Records stock movement operations
    /// </summary>
    void RecordStockMovement(StockMovementType movementType, int quantity, Guid productId);
    
    /// <summary>
    /// Records when low stock alert is triggered
    /// </summary>
    void RecordLowStockAlert(Guid productId, int currentStock, int minimumThreshold);
    
    /// <summary>
    /// Records product creation
    /// </summary>
    void RecordProductCreated(Product product);
    
    /// <summary>
    /// Records stock level updates
    /// </summary>
    void RecordStockUpdate(Guid productId, int previousLevel, int newLevel);
    
    /// <summary>
    /// Records processing time for operations
    /// </summary>
    void RecordProcessingTime(string operation, TimeSpan duration);
    
    /// <summary>
    /// Updates current stock level gauge
    /// </summary>
    void UpdateStockLevel(Guid productId, string productName, int currentLevel);
}