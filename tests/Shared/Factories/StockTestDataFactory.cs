using Bogus;
using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;

namespace ECommerceHub.Tests.Shared.Factories;

/// <summary>
/// Test data factory for creating Stock domain entities using Bogus
/// </summary>
public static class StockTestDataFactory
{
    private static readonly Faker Faker = new();

    /// <summary>
    /// Creates a valid StockItem with default values
    /// </summary>
    public static StockItem CreateValidStockItem(
        Guid? productId = null,
        Guid? warehouseId = null,
        int? initialQuantity = null,
        int? reorderLevel = null,
        int? reorderQuantity = null,
        string? location = null,
        DateTime? expiryDate = null,
        string? batchNumber = null)
    {
        return new StockItem(
            productId ?? Guid.NewGuid(),
            warehouseId ?? Guid.NewGuid(),
            initialQuantity ?? Faker.Random.Int(0, 1000),
            reorderLevel ?? Faker.Random.Int(0, 50),
            reorderQuantity ?? Faker.Random.Int(50, 200),
            location ?? $"A{Faker.Random.Int(1, 10)}-{Faker.Random.Int(1, 20)}",
            expiryDate,
            batchNumber ?? Faker.Random.AlphaNumeric(8).ToUpper());
    }

    /// <summary>
    /// Creates multiple valid stock items
    /// </summary>
    public static List<StockItem> CreateValidStockItems(int count)
    {
        return Enumerable.Range(0, count)
            .Select(_ => CreateValidStockItem())
            .ToList();
    }

    /// <summary>
    /// Creates a valid Product
    /// </summary>
    public static Product CreateValidProduct(
        string? name = null,
        string? description = null,
        string? sku = null,
        string? category = null,
        bool? isActive = null)
    {
        return new Product(
            name ?? Faker.Commerce.ProductName(),
            description ?? Faker.Lorem.Sentence(10),
            sku ?? Faker.Commerce.Ean13(),
            category ?? Faker.Commerce.Categories(1).First(),
            isActive ?? true);
    }

    /// <summary>
    /// Creates a valid Warehouse
    /// </summary>
    public static Warehouse CreateValidWarehouse(
        string? name = null,
        string? code = null,
        string? address = null,
        bool? isActive = null)
    {
        return new Warehouse(
            name ?? $"{Faker.Address.City()} Warehouse",
            code ?? Faker.Random.String(3, 3, 'A', 'Z'),
            address ?? Faker.Address.FullAddress(),
            isActive ?? true);
    }

    /// <summary>
    /// Creates a valid StockMovement
    /// </summary>
    public static StockMovement CreateValidStockMovement(
        Guid? productId = null,
        Guid? warehouseId = null,
        StockMovementType? movementType = null,
        int? quantity = null,
        string? referenceId = null,
        string? notes = null)
    {
        return new StockMovement(
            productId ?? Guid.NewGuid(),
            warehouseId ?? Guid.NewGuid(),
            movementType ?? Faker.PickRandom<StockMovementType>(),
            quantity ?? Faker.Random.Int(-100, 100),
            referenceId ?? Guid.NewGuid().ToString(),
            notes ?? Faker.Lorem.Sentence());
    }

    /// <summary>
    /// Creates a valid StockReservation
    /// </summary>
    public static StockReservation CreateValidStockReservation(
        Guid? productId = null,
        Guid? warehouseId = null,
        int? quantity = null,
        string? orderId = null,
        DateTime? expiresAt = null)
    {
        return new StockReservation(
            productId ?? Guid.NewGuid(),
            warehouseId ?? Guid.NewGuid(),
            quantity ?? Faker.Random.Int(1, 50),
            orderId ?? Guid.NewGuid().ToString(),
            expiresAt ?? DateTime.UtcNow.AddHours(Faker.Random.Int(1, 24)));
    }

    /// <summary>
    /// Creates a stock item builder for fluent test setup
    /// </summary>
    public static StockItemBuilder Builder() => new();
}

/// <summary>
/// Builder pattern for creating test stock items with fluent API
/// </summary>
public class StockItemBuilder
{
    private Guid _productId = Guid.NewGuid();
    private Guid _warehouseId = Guid.NewGuid();
    private int _initialQuantity = 100;
    private int _reorderLevel = 10;
    private int _reorderQuantity = 50;
    private string? _location;
    private DateTime? _expiryDate;
    private string? _batchNumber;

    public StockItemBuilder WithProduct(Guid productId)
    {
        _productId = productId;
        return this;
    }

    public StockItemBuilder WithWarehouse(Guid warehouseId)
    {
        _warehouseId = warehouseId;
        return this;
    }

    public StockItemBuilder WithQuantity(int quantity)
    {
        _initialQuantity = quantity;
        return this;
    }

    public StockItemBuilder WithReorderParameters(int reorderLevel, int reorderQuantity)
    {
        _reorderLevel = reorderLevel;
        _reorderQuantity = reorderQuantity;
        return this;
    }

    public StockItemBuilder WithLocation(string location)
    {
        _location = location;
        return this;
    }

    public StockItemBuilder WithExpiryDate(DateTime expiryDate)
    {
        _expiryDate = expiryDate;
        return this;
    }

    public StockItemBuilder WithBatchNumber(string batchNumber)
    {
        _batchNumber = batchNumber;
        return this;
    }

    public StockItemBuilder AsExpired()
    {
        _expiryDate = DateTime.UtcNow.AddDays(-1);
        return this;
    }

    public StockItemBuilder AsExpiringSoon(int daysFromNow = 5)
    {
        _expiryDate = DateTime.UtcNow.AddDays(daysFromNow);
        return this;
    }

    public StockItemBuilder AsBelowReorderLevel()
    {
        _initialQuantity = _reorderLevel - 1;
        return this;
    }

    public StockItemBuilder AsOutOfStock()
    {
        _initialQuantity = 0;
        return this;
    }

    public StockItem Build()
    {
        return new StockItem(
            _productId,
            _warehouseId,
            _initialQuantity,
            _reorderLevel,
            _reorderQuantity,
            _location,
            _expiryDate,
            _batchNumber);
    }
}