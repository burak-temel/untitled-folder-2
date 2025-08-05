using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.StockService.Domain.Entities;

/// <summary>
/// Represents stock levels for a specific product in a specific warehouse
/// </summary>
public class StockItem : BaseEntity
{
    private readonly List<StockMovement> _stockMovements = new();

    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; private set; }

    /// <summary>
    /// Warehouse identifier
    /// </summary>
    public Guid WarehouseId { get; private set; }

    /// <summary>
    /// Current available quantity
    /// </summary>
    public int QuantityAvailable { get; private set; }

    /// <summary>
    /// Quantity reserved for orders
    /// </summary>
    public int QuantityReserved { get; private set; }

    /// <summary>
    /// Reorder level - when to order more stock
    /// </summary>
    public int ReorderLevel { get; private set; }

    /// <summary>
    /// Reorder quantity - how much to order when restocking
    /// </summary>
    public int ReorderQuantity { get; private set; }

    /// <summary>
    /// Location within the warehouse (e.g., aisle, shelf)
    /// </summary>
    public string? Location { get; private set; }

    /// <summary>
    /// Expiry date for perishable products
    /// </summary>
    public DateTime? ExpiryDate { get; private set; }

    /// <summary>
    /// Batch/Lot number for tracking
    /// </summary>
    public string? BatchNumber { get; private set; }

    /// <summary>
    /// Date when stock was last counted/verified
    /// </summary>
    public DateTime? LastStockTakeDate { get; private set; }

    /// <summary>
    /// Navigation property to Product
    /// </summary>
    public Product Product { get; private set; } = null!;

    /// <summary>
    /// Navigation property to Warehouse
    /// </summary>
    public Warehouse Warehouse { get; private set; } = null!;

    /// <summary>
    /// Read-only collection of stock movements
    /// </summary>
    public IReadOnlyList<StockMovement> StockMovements => _stockMovements.AsReadOnly();

    /// <summary>
    /// Total quantity (available + reserved)
    /// </summary>
    public int TotalQuantity => QuantityAvailable + QuantityReserved;

    // Private constructor for EF Core
    private StockItem()
    {
    }

    /// <summary>
    /// Creates a new stock item
    /// </summary>
    public StockItem(
        Guid productId,
        Guid warehouseId,
        int initialQuantity = 0,
        int reorderLevel = 0,
        int reorderQuantity = 0,
        string? location = null,
        DateTime? expiryDate = null,
        string? batchNumber = null)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product ID cannot be empty", nameof(productId));

        if (warehouseId == Guid.Empty)
            throw new ArgumentException("Warehouse ID cannot be empty", nameof(warehouseId));

        if (initialQuantity < 0)
            throw new ArgumentException("Initial quantity cannot be negative", nameof(initialQuantity));

        if (reorderLevel < 0)
            throw new ArgumentException("Reorder level cannot be negative", nameof(reorderLevel));

        if (reorderQuantity < 0)
            throw new ArgumentException("Reorder quantity cannot be negative", nameof(reorderQuantity));

        if (expiryDate.HasValue && expiryDate.Value <= DateTime.UtcNow)
            throw new ArgumentException("Expiry date must be in the future", nameof(expiryDate));

        ProductId = productId;
        WarehouseId = warehouseId;
        QuantityAvailable = initialQuantity;
        QuantityReserved = 0;
        ReorderLevel = reorderLevel;
        ReorderQuantity = reorderQuantity;
        Location = location?.Trim();
        ExpiryDate = expiryDate;
        BatchNumber = batchNumber?.Trim();
    }

    /// <summary>
    /// Adds stock to available quantity
    /// </summary>
    public void AddStock(int quantity, string? referenceId = null, string? notes = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        QuantityAvailable += quantity;
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.Received,
            quantity,
            referenceId,
            notes);

        _stockMovements.Add(movement);
    }

    /// <summary>
    /// Removes stock from available quantity
    /// </summary>
    public void RemoveStock(int quantity, string? referenceId = null, string? notes = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        if (quantity > QuantityAvailable)
            throw new InvalidOperationException($"Insufficient stock. Available: {QuantityAvailable}, Requested: {quantity}");

        QuantityAvailable -= quantity;
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.Sold,
            -quantity,
            referenceId,
            notes);

        _stockMovements.Add(movement);
    }

    /// <summary>
    /// Reserves stock for an order
    /// </summary>
    public void ReserveStock(int quantity, string? referenceId = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        if (quantity > QuantityAvailable)
            throw new InvalidOperationException($"Insufficient stock to reserve. Available: {QuantityAvailable}, Requested: {quantity}");

        QuantityAvailable -= quantity;
        QuantityReserved += quantity;
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.Reserved,
            -quantity,
            referenceId,
            $"Reserved {quantity} units");

        _stockMovements.Add(movement);
    }

    /// <summary>
    /// Releases reserved stock back to available
    /// </summary>
    public void ReleaseReservation(int quantity, string? referenceId = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        if (quantity > QuantityReserved)
            throw new InvalidOperationException($"Cannot release more than reserved. Reserved: {QuantityReserved}, Requested: {quantity}");

        QuantityReserved -= quantity;
        QuantityAvailable += quantity;
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.ReservationReleased,
            quantity,
            referenceId,
            $"Released {quantity} units from reservation");

        _stockMovements.Add(movement);
    }

    /// <summary>
    /// Confirms sale of reserved stock
    /// </summary>
    public void ConfirmSale(int quantity, string? referenceId = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        if (quantity > QuantityReserved)
            throw new InvalidOperationException($"Cannot confirm sale of more than reserved. Reserved: {QuantityReserved}, Requested: {quantity}");

        QuantityReserved -= quantity;
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.Sold,
            -quantity,
            referenceId,
            $"Confirmed sale of {quantity} units");

        _stockMovements.Add(movement);
    }

    /// <summary>
    /// Adjusts stock levels (for inventory corrections)
    /// </summary>
    public void AdjustStock(int newQuantity, string? referenceId = null, string? reason = null)
    {
        if (newQuantity < 0)
            throw new ArgumentException("New quantity cannot be negative", nameof(newQuantity));

        var difference = newQuantity - QuantityAvailable;
        QuantityAvailable = newQuantity;
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.Adjustment,
            difference,
            referenceId,
            reason ?? $"Stock adjusted by {difference} units");

        _stockMovements.Add(movement);
    }

    /// <summary>
    /// Updates reorder parameters
    /// </summary>
    public void UpdateReorderParameters(int reorderLevel, int reorderQuantity)
    {
        if (reorderLevel < 0)
            throw new ArgumentException("Reorder level cannot be negative", nameof(reorderLevel));

        if (reorderQuantity < 0)
            throw new ArgumentException("Reorder quantity cannot be negative", nameof(reorderQuantity));

        ReorderLevel = reorderLevel;
        ReorderQuantity = reorderQuantity;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the location within the warehouse
    /// </summary>
    public void UpdateLocation(string? location)
    {
        Location = location?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates expiry date and batch information
    /// </summary>
    public void UpdateBatchInfo(DateTime? expiryDate, string? batchNumber)
    {
        if (expiryDate.HasValue && expiryDate.Value <= DateTime.UtcNow)
            throw new ArgumentException("Expiry date must be in the future", nameof(expiryDate));

        ExpiryDate = expiryDate;
        BatchNumber = batchNumber?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Records a stock take
    /// </summary>
    public void RecordStockTake(int actualQuantity, string? referenceId = null)
    {
        LastStockTakeDate = DateTime.UtcNow;
        
        if (actualQuantity != QuantityAvailable)
        {
            AdjustStock(actualQuantity, referenceId, $"Stock take - actual: {actualQuantity}, system: {QuantityAvailable}");
        }
        else
        {
            UpdateTimestamp();
        }
    }

    /// <summary>
    /// Checks if stock is below reorder level
    /// </summary>
    public bool IsBelowReorderLevel()
    {
        return QuantityAvailable <= ReorderLevel;
    }

    /// <summary>
    /// Checks if stock is expired
    /// </summary>
    public bool IsExpired()
    {
        return ExpiryDate.HasValue && ExpiryDate.Value <= DateTime.UtcNow;
    }

    /// <summary>
    /// Checks if stock is expiring soon (within specified days)
    /// </summary>
    public bool IsExpiringSoon(int daysThreshold = 30)
    {
        if (!ExpiryDate.HasValue)
            return false;

        return ExpiryDate.Value <= DateTime.UtcNow.AddDays(daysThreshold);
    }

    /// <summary>
    /// Commits a reservation by converting reserved stock to sold/used stock
    /// </summary>
    public void CommitReservation(int quantity, string? referenceId = null, string? notes = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        if (QuantityReserved < quantity)
            throw new InvalidOperationException($"Cannot commit {quantity} units - only {QuantityReserved} units are reserved");

        // Move from reserved to deducted
        QuantityReserved -= quantity;
        // Note: QuantityAvailable doesn't change as it was already reduced during reservation
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.Sold,
            -quantity,
            referenceId,
            notes ?? $"Committed reservation of {quantity} units");

        _stockMovements.Add(movement);
    }

    /// <summary>
    /// Directly deducts stock from available quantity (bypassing reservation)
    /// </summary>
    public void DeductStock(int quantity, string? referenceId = null, string? notes = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        if (QuantityAvailable < quantity)
            throw new InvalidOperationException($"Cannot deduct {quantity} units - only {QuantityAvailable} units are available");

        QuantityAvailable -= quantity;
        UpdateTimestamp();

        // Create stock movement record
        var movement = new StockMovement(
            ProductId,
            WarehouseId,
            Enums.StockMovementType.Sold,
            -quantity,
            referenceId,
            notes ?? $"Direct stock deduction of {quantity} units");

        _stockMovements.Add(movement);
    }
}