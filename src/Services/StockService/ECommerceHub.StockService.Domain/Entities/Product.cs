using ECommerceHub.Shared.Domain.Entities;
using ECommerceHub.Shared.Domain.ValueObjects;

namespace ECommerceHub.StockService.Domain.Entities;

/// <summary>
/// Represents a product in the stock management system
/// </summary>
public class Product : BaseEntity, IAggregateRoot
{
    private readonly List<StockItem> _stockItems = new();

    /// <summary>
    /// Product name
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Product description
    /// </summary>
    public string Description { get; private set; }

    /// <summary>
    /// Stock Keeping Unit - unique product identifier
    /// </summary>
    public string SKU { get; private set; }

    /// <summary>
    /// Product category identifier
    /// </summary>
    public Guid CategoryId { get; private set; }

    /// <summary>
    /// Current price of the product
    /// </summary>
    public Money Price { get; private set; }

    /// <summary>
    /// Cost price (for margin calculations)
    /// </summary>
    public Money? CostPrice { get; private set; }

    /// <summary>
    /// Minimum stock level threshold
    /// </summary>
    public int MinimumStockLevel { get; private set; }

    /// <summary>
    /// Product dimensions in centimeters (Length x Width x Height)
    /// </summary>
    public string? Dimensions { get; private set; }

    /// <summary>
    /// Product weight in grams
    /// </summary>
    public decimal? Weight { get; private set; }

    /// <summary>
    /// Barcode/UPC for the product
    /// </summary>
    public string? Barcode { get; private set; }

    /// <summary>
    /// Whether the product is currently active
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Whether the product is currently available for sale
    /// </summary>
    public bool IsAvailableForSale { get; private set; }

    /// <summary>
    /// Product tags for categorization and search
    /// </summary>
    public string[] Tags { get; private set; }

    /// <summary>
    /// Read-only collection of stock items for this product
    /// </summary>
    public IReadOnlyList<StockItem> StockItems => _stockItems.AsReadOnly();

    /// <summary>
    /// Total available quantity across all warehouses
    /// </summary>
    public int TotalAvailableQuantity => _stockItems.Sum(si => si.QuantityAvailable);

    /// <summary>
    /// Total reserved quantity across all warehouses
    /// </summary>
    public int TotalReservedQuantity => _stockItems.Sum(si => si.QuantityReserved);

    // Private constructor for EF Core
    private Product()
    {
        Name = string.Empty;
        Description = string.Empty;
        SKU = string.Empty;
        Price = null!;
        Tags = Array.Empty<string>();
    }

    /// <summary>
    /// Creates a new product
    /// </summary>
    public Product(
        string name,
        string description,
        string sku,
        Guid categoryId,
        Money price,
        int minimumStockLevel = 0,
        Money? costPrice = null,
        string? dimensions = null,
        decimal? weight = null,
        string? barcode = null,
        string[]? tags = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name cannot be empty", nameof(name));

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Product description cannot be empty", nameof(description));

        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("Product SKU cannot be empty", nameof(sku));

        if (categoryId == Guid.Empty)
            throw new ArgumentException("Category ID cannot be empty", nameof(categoryId));

        if (minimumStockLevel < 0)
            throw new ArgumentException("Minimum stock level cannot be negative", nameof(minimumStockLevel));

        if (weight.HasValue && weight.Value < 0)
            throw new ArgumentException("Weight cannot be negative", nameof(weight));

        Name = name.Trim();
        Description = description.Trim();
        SKU = sku.Trim().ToUpperInvariant();
        CategoryId = categoryId;
        Price = price ?? throw new ArgumentNullException(nameof(price));
        CostPrice = costPrice;
        MinimumStockLevel = minimumStockLevel;
        Dimensions = dimensions?.Trim();
        Weight = weight;
        Barcode = barcode?.Trim();
        Tags = tags ?? Array.Empty<string>();
        IsActive = true;
        IsAvailableForSale = true;
    }

    /// <summary>
    /// Updates product information
    /// </summary>
    public void UpdateInfo(
        string name,
        string description,
        string? dimensions = null,
        decimal? weight = null,
        string? barcode = null,
        string[]? tags = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name cannot be empty", nameof(name));

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Product description cannot be empty", nameof(description));

        if (weight.HasValue && weight.Value < 0)
            throw new ArgumentException("Weight cannot be negative", nameof(weight));

        Name = name.Trim();
        Description = description.Trim();
        Dimensions = dimensions?.Trim();
        Weight = weight;
        Barcode = barcode?.Trim();
        Tags = tags ?? Array.Empty<string>();
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the product price
    /// </summary>
    public void UpdatePrice(Money newPrice)
    {
        Price = newPrice ?? throw new ArgumentNullException(nameof(newPrice));
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the cost price
    /// </summary>
    public void UpdateCostPrice(Money? costPrice)
    {
        CostPrice = costPrice;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the minimum stock level
    /// </summary>
    public void UpdateMinimumStockLevel(int minimumStockLevel)
    {
        if (minimumStockLevel < 0)
            throw new ArgumentException("Minimum stock level cannot be negative", nameof(minimumStockLevel));

        MinimumStockLevel = minimumStockLevel;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the category
    /// </summary>
    public void UpdateCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
            throw new ArgumentException("Category ID cannot be empty", nameof(categoryId));

        CategoryId = categoryId;
        UpdateTimestamp();
    }

    /// <summary>
    /// Activates the product
    /// </summary>
    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
        UpdateTimestamp();
    }

    /// <summary>
    /// Deactivates the product
    /// </summary>
    public void Deactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;
        IsAvailableForSale = false;
        UpdateTimestamp();
    }

    /// <summary>
    /// Makes the product available for sale
    /// </summary>
    public void MakeAvailableForSale()
    {
        if (!IsActive)
            throw new InvalidOperationException("Cannot make inactive product available for sale");

        IsAvailableForSale = true;
        UpdateTimestamp();
    }

    /// <summary>
    /// Makes the product unavailable for sale
    /// </summary>
    public void MakeUnavailableForSale()
    {
        IsAvailableForSale = false;
        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if the product is below minimum stock level
    /// </summary>
    public bool IsBelowMinimumStock()
    {
        return TotalAvailableQuantity < MinimumStockLevel;
    }

    /// <summary>
    /// Gets the profit margin percentage
    /// </summary>
    public decimal? GetProfitMarginPercentage()
    {
        if (CostPrice == null || CostPrice.Amount == 0)
            return null;

        var profit = Price.Amount - CostPrice.Amount;
        return Math.Round((profit / CostPrice.Amount) * 100, 2);
    }
}