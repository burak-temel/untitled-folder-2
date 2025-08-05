using ECommerceHub.Shared.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;

namespace ECommerceHub.StockService.Domain.Entities;

/// <summary>
/// Represents a stock movement transaction for audit and tracking purposes
/// </summary>
public class StockMovement : BaseEntity
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; private set; }

    /// <summary>
    /// Warehouse identifier
    /// </summary>
    public Guid WarehouseId { get; private set; }

    /// <summary>
    /// Type of stock movement
    /// </summary>
    public StockMovementType MovementType { get; private set; }

    /// <summary>
    /// Quantity change (positive for additions, negative for subtractions)
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// Reference ID (e.g., order ID, receipt ID, adjustment ID)
    /// </summary>
    public string? ReferenceId { get; private set; }

    /// <summary>
    /// Additional notes or description
    /// </summary>
    public string? Notes { get; private set; }

    /// <summary>
    /// Timestamp when the movement occurred
    /// </summary>
    public DateTime MovementTimestamp { get; private set; }

    /// <summary>
    /// Previous stock level before this movement
    /// </summary>
    public int PreviousStockLevel { get; private set; }

    /// <summary>
    /// New stock level after this movement
    /// </summary>
    public int NewStockLevel { get; private set; }

    /// <summary>
    /// User who initiated the movement
    /// </summary>
    public string? InitiatedBy { get; private set; }

    /// <summary>
    /// Source warehouse for transfers
    /// </summary>
    public Guid? SourceWarehouseId { get; private set; }

    /// <summary>
    /// Destination warehouse for transfers
    /// </summary>
    public Guid? DestinationWarehouseId { get; private set; }

    /// <summary>
    /// Unit cost at the time of movement (for cost tracking)
    /// </summary>
    public decimal? UnitCost { get; private set; }

    /// <summary>
    /// Total cost of the movement
    /// </summary>
    public decimal? TotalCost { get; private set; }

    /// <summary>
    /// Navigation property to Product
    /// </summary>
    public Product Product { get; private set; } = null!;

    /// <summary>
    /// Navigation property to Warehouse
    /// </summary>
    public Warehouse Warehouse { get; private set; } = null!;

    /// <summary>
    /// Navigation property to Source Warehouse (for transfers)
    /// </summary>
    public Warehouse? SourceWarehouse { get; private set; }

    /// <summary>
    /// Navigation property to Destination Warehouse (for transfers)
    /// </summary>
    public Warehouse? DestinationWarehouse { get; private set; }

    // Private constructor for EF Core
    private StockMovement()
    {
    }

    /// <summary>
    /// Creates a new stock movement
    /// </summary>
    public StockMovement(
        Guid productId,
        Guid warehouseId,
        StockMovementType movementType,
        int quantity,
        string? referenceId = null,
        string? notes = null,
        int previousStockLevel = 0,
        int newStockLevel = 0,
        string? initiatedBy = null,
        decimal? unitCost = null)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product ID cannot be empty", nameof(productId));

        if (warehouseId == Guid.Empty)
            throw new ArgumentException("Warehouse ID cannot be empty", nameof(warehouseId));

        if (quantity == 0)
            throw new ArgumentException("Quantity cannot be zero", nameof(quantity));

        ProductId = productId;
        WarehouseId = warehouseId;
        MovementType = movementType;
        Quantity = quantity;
        ReferenceId = referenceId?.Trim();
        Notes = notes?.Trim();
        MovementTimestamp = DateTime.UtcNow;
        PreviousStockLevel = previousStockLevel;
        NewStockLevel = newStockLevel;
        InitiatedBy = initiatedBy?.Trim();
        UnitCost = unitCost;
        TotalCost = unitCost.HasValue ? Math.Abs(quantity) * unitCost.Value : null;
    }

    /// <summary>
    /// Creates a stock movement for warehouse transfers
    /// </summary>
    public static StockMovement CreateTransferOut(
        Guid productId,
        Guid sourceWarehouseId,
        Guid destinationWarehouseId,
        int quantity,
        string? referenceId = null,
        string? notes = null,
        int previousStockLevel = 0,
        int newStockLevel = 0,
        string? initiatedBy = null,
        decimal? unitCost = null)
    {
        if (sourceWarehouseId == destinationWarehouseId)
            throw new ArgumentException("Source and destination warehouses cannot be the same");

        var movement = new StockMovement(
            productId,
            sourceWarehouseId,
            StockMovementType.TransferOut,
            -Math.Abs(quantity), // Always negative for transfer out
            referenceId,
            notes,
            previousStockLevel,
            newStockLevel,
            initiatedBy,
            unitCost)
        {
            SourceWarehouseId = sourceWarehouseId,
            DestinationWarehouseId = destinationWarehouseId
        };

        return movement;
    }

    /// <summary>
    /// Creates a stock movement for warehouse transfers (incoming)
    /// </summary>
    public static StockMovement CreateTransferIn(
        Guid productId,
        Guid sourceWarehouseId,
        Guid destinationWarehouseId,
        int quantity,
        string? referenceId = null,
        string? notes = null,
        int previousStockLevel = 0,
        int newStockLevel = 0,
        string? initiatedBy = null,
        decimal? unitCost = null)
    {
        if (sourceWarehouseId == destinationWarehouseId)
            throw new ArgumentException("Source and destination warehouses cannot be the same");

        var movement = new StockMovement(
            productId,
            destinationWarehouseId,
            StockMovementType.TransferIn,
            Math.Abs(quantity), // Always positive for transfer in
            referenceId,
            notes,
            previousStockLevel,
            newStockLevel,
            initiatedBy,
            unitCost)
        {
            SourceWarehouseId = sourceWarehouseId,
            DestinationWarehouseId = destinationWarehouseId
        };

        return movement;
    }

    /// <summary>
    /// Updates the stock levels for audit purposes
    /// </summary>
    public void UpdateStockLevels(int previousLevel, int newLevel)
    {
        PreviousStockLevel = previousLevel;
        NewStockLevel = newLevel;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates cost information
    /// </summary>
    public void UpdateCostInfo(decimal unitCost)
    {
        if (unitCost < 0)
            throw new ArgumentException("Unit cost cannot be negative", nameof(unitCost));

        UnitCost = unitCost;
        TotalCost = Math.Abs(Quantity) * unitCost;
        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if this is a transfer movement
    /// </summary>
    public bool IsTransfer()
    {
        return MovementType == StockMovementType.TransferIn || MovementType == StockMovementType.TransferOut;
    }

    /// <summary>
    /// Checks if this movement increases stock
    /// </summary>
    public bool IncreasesStock()
    {
        return Quantity > 0;
    }

    /// <summary>
    /// Checks if this movement decreases stock
    /// </summary>
    public bool DecreasesStock()
    {
        return Quantity < 0;
    }

    /// <summary>
    /// Gets the absolute quantity (without sign)
    /// </summary>
    public int GetAbsoluteQuantity()
    {
        return Math.Abs(Quantity);
    }
}