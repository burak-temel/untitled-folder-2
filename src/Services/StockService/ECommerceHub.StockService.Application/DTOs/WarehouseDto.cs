namespace ECommerceHub.StockService.Application.DTOs;

public class WarehouseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ContactInfo { get; set; }
    public string? Manager { get; set; }
    public bool IsActive { get; set; }
    public int? MaxCapacity { get; set; }
    public decimal UtilizationPercentage { get; set; }
    public int TotalProducts { get; set; }
    public int TotalQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateWarehouseDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ContactInfo { get; set; }
    public string? Manager { get; set; }
    public int? MaxCapacity { get; set; }
}

public class UpdateWarehouseDto
{
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ContactInfo { get; set; }
    public string? Manager { get; set; }
}