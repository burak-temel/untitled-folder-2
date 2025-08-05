namespace ECommerceHub.StockService.Application.DTOs;

public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public decimal Price { get; set; }
    public string PriceCurrency { get; set; } = string.Empty;
    public decimal? CostPrice { get; set; }
    public string? CostPriceCurrency { get; set; }
    public int MinimumStockLevel { get; set; }
    public string? Dimensions { get; set; }
    public decimal? Weight { get; set; }
    public string? Barcode { get; set; }
    public bool IsActive { get; set; }
    public bool IsAvailableForSale { get; set; }
    public string[] Tags { get; set; } = Array.Empty<string>();
    public int TotalAvailableQuantity { get; set; }
    public int TotalReservedQuantity { get; set; }
    public decimal? ProfitMarginPercentage { get; set; }
    public bool IsBelowMinimumStock { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public decimal Price { get; set; }
    public string PriceCurrency { get; set; } = "USD";
    public decimal? CostPrice { get; set; }
    public string? CostPriceCurrency { get; set; }
    public int MinimumStockLevel { get; set; }
    public string? Dimensions { get; set; }
    public decimal? Weight { get; set; }
    public string? Barcode { get; set; }
    public string[]? Tags { get; set; }
}

public class UpdateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Dimensions { get; set; }
    public decimal? Weight { get; set; }
    public string? Barcode { get; set; }
    public string[]? Tags { get; set; }
}