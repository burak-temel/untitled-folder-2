using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;
using Prometheus;

namespace ECommerceHub.StockService.Application.Services;

/// <summary>
/// Service for recording business metrics related to stock operations using Prometheus
/// </summary>
public class StockMetricsService : IStockMetricsService
{
    // Stock reservation metrics
    private static readonly Counter StockReservationsTotal = Metrics
        .CreateCounter("stock_reservations_total", "Total number of stock reservation attempts", 
            new[] { "success" });
    
    private static readonly Histogram StockReservationItemsHistogram = Metrics
        .CreateHistogram("stock_reservation_items_count", "Number of items in stock reservations");
    
    private static readonly Histogram StockReservationQuantityHistogram = Metrics
        .CreateHistogram("stock_reservation_quantity_total", "Total quantity in stock reservations");
    
    // Stock release metrics
    private static readonly Counter StockReleasesTotal = Metrics
        .CreateCounter("stock_releases_total", "Total number of stock release attempts", 
            new[] { "success" });
    
    // Stock movement metrics
    private static readonly Counter StockMovementsTotal = Metrics
        .CreateCounter("stock_movements_total", "Total number of stock movements", 
            new[] { "movement_type" });
    
    private static readonly Histogram StockMovementQuantityHistogram = Metrics
        .CreateHistogram("stock_movement_quantity", "Quantity involved in stock movements", 
            new[] { "movement_type" });
    
    // Low stock alerts
    private static readonly Counter LowStockAlertsTotal = Metrics
        .CreateCounter("low_stock_alerts_total", "Total number of low stock alerts triggered");
    
    // Product metrics
    private static readonly Counter ProductsCreatedTotal = Metrics
        .CreateCounter("products_created_total", "Total number of products created");
    
    private static readonly Gauge CurrentStockLevels = Metrics
        .CreateGauge("current_stock_levels", "Current stock levels for products", 
            new[] { "product_id", "product_name" });
    
    // Processing time metrics
    private static readonly Histogram StockProcessingDuration = Metrics
        .CreateHistogram("stock_processing_duration_seconds", "Time spent processing stock operations", 
            new[] { "operation" });
    
    // Stock updates
    private static readonly Counter StockUpdatesTotal = Metrics
        .CreateCounter("stock_updates_total", "Total number of stock level updates", 
            new[] { "direction" });
    
    private static readonly Histogram StockUpdateDeltaHistogram = Metrics
        .CreateHistogram("stock_update_delta", "Change in stock levels during updates");

    public void RecordStockReservation(bool successful, int itemCount, int totalQuantity)
    {
        StockReservationsTotal.WithLabels(successful.ToString().ToLower()).Inc();
        StockReservationItemsHistogram.Observe(itemCount);
        StockReservationQuantityHistogram.Observe(totalQuantity);
    }

    public void RecordStockRelease(bool successful, int itemCount, int totalQuantity)
    {
        StockReleasesTotal.WithLabels(successful.ToString().ToLower()).Inc();
    }

    public void RecordStockMovement(StockMovementType movementType, int quantity, Guid productId)
    {
        StockMovementsTotal.WithLabels(movementType.ToString()).Inc();
        StockMovementQuantityHistogram.WithLabels(movementType.ToString()).Observe(quantity);
    }

    public void RecordLowStockAlert(Guid productId, int currentStock, int minimumThreshold)
    {
        LowStockAlertsTotal.Inc();
    }

    public void RecordProductCreated(Product product)
    {
        ProductsCreatedTotal.Inc();
        
        // Update stock level gauge for the new product
        UpdateStockLevel(product.Id, product.Name, product.StockItems.Sum(s => s.QuantityAvailable));
    }

    public void RecordStockUpdate(Guid productId, int previousLevel, int newLevel)
    {
        var delta = newLevel - previousLevel;
        var direction = delta > 0 ? "increase" : delta < 0 ? "decrease" : "no_change";
        
        StockUpdatesTotal.WithLabels(direction).Inc();
        StockUpdateDeltaHistogram.Observe(Math.Abs(delta));
    }

    public void RecordProcessingTime(string operation, TimeSpan duration)
    {
        StockProcessingDuration.WithLabels(operation).Observe(duration.TotalSeconds);
    }

    public void UpdateStockLevel(Guid productId, string productName, int currentLevel)
    {
        // Sanitize product name for metric label
        var sanitizedName = SanitizeMetricLabel(productName);
        CurrentStockLevels.WithLabels(productId.ToString(), sanitizedName).Set(currentLevel);
    }
    
    private static string SanitizeMetricLabel(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return "unknown";
            
        // Convert to lowercase and limit length for better metric labels
        var sanitized = input.ToLowerInvariant().Trim();
        if (sanitized.Length > 50)
            sanitized = sanitized[..50];
            
        // Replace spaces and special characters with underscores
        return System.Text.RegularExpressions.Regex.Replace(sanitized, @"[^a-z0-9]", "_");
    }
}