using ECommerceHub.StockService.Domain.Enums;

namespace ECommerceHub.StockService.Application.DTOs;

public class StockItemDto
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSKU { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public string WarehouseCode { get; set; } = string.Empty;
    public int QuantityAvailable { get; set; }
    public int QuantityReserved { get; set; }
    public int TotalQuantity { get; set; }
    public int ReorderLevel { get; set; }
    public int ReorderQuantity { get; set; }
    public string? Location { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? BatchNumber { get; set; }
    public DateTime? LastStockTakeDate { get; set; }
    public bool IsBelowReorderLevel { get; set; }
    public bool IsExpired { get; set; }
    public bool IsExpiringSoon { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class StockLevelDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSKU { get; set; } = string.Empty;
    public int TotalAvailable { get; set; }
    public int TotalReserved { get; set; }
    public int TotalQuantity { get; set; }
    public int TotalAvailableQuantity { get; set; }
    public int TotalReservedQuantity { get; set; }
    public int TotalOnHandQuantity { get; set; }
    public int LowStockThreshold { get; set; }
    public List<WarehouseStockDto> WarehouseStocks { get; set; } = new();
}

public class WarehouseStockDto
{
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public string WarehouseCode { get; set; } = string.Empty;
    public int QuantityAvailable { get; set; }
    public int QuantityReserved { get; set; }
    public int QuantityOnHand { get; set; }
    public int TotalQuantity { get; set; }
    public string? Location { get; set; }
}

public class StockAvailabilityDto
{
    public Guid ProductId { get; set; }
    public string ProductSKU { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public int RequestedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public Guid? PreferredWarehouseId { get; set; }
    public List<WarehouseAvailabilityDto> WarehouseAvailability { get; set; } = new();
}

public class WarehouseAvailabilityDto
{
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public int AvailableQuantity { get; set; }
    public bool CanFulfill { get; set; }
}

public class StockReservationDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid OrderId { get; set; }
    public Guid? OrderLineItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSKU { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime ExpiresAt { get; set; }
    public StockReservationStatus Status { get; set; }
    public string? Reference { get; set; }
    public string? Reason { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public bool IsActive { get; set; }
    public bool IsExpired { get; set; }
    public TimeSpan RemainingTime { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class StockMovementDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSKU { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public StockMovementType MovementType { get; set; }
    public int Quantity { get; set; }
    public string? ReferenceId { get; set; }
    public string? Notes { get; set; }
    public DateTime MovementTimestamp { get; set; }
    public int PreviousStockLevel { get; set; }
    public int NewStockLevel { get; set; }
    public string? InitiatedBy { get; set; }
    public Guid? SourceWarehouseId { get; set; }
    public Guid? DestinationWarehouseId { get; set; }
    public string? SourceWarehouseName { get; set; }
    public string? DestinationWarehouseName { get; set; }
    public decimal? UnitCost { get; set; }
    public decimal? TotalCost { get; set; }
    public bool IsTransfer { get; set; }
}

public class CheckAvailabilityRequestDto
{
    public List<StockCheckItemDto> Items { get; set; } = new();
    public Guid? PreferredWarehouseId { get; set; }
}

public class StockCheckItemDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

public class StockAdjustmentDto
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public int NewQuantity { get; set; }
    public string? Reference { get; set; }
    public string? Reason { get; set; }
}

public class ReserveStockRequestDto
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid OrderId { get; set; }
    public Guid? OrderLineItemId { get; set; }
    public int Quantity { get; set; }
    public int ExpirationMinutes { get; set; } = 15;
    public string? Reference { get; set; }
    public string? Reason { get; set; }
}

public class ReleaseStockRequestDto
{
    public Guid ReservationId { get; set; }
    public string? Reason { get; set; }
}

public class CommitStockReservationRequestDto
{
    public Guid ReservationId { get; set; }
    public Guid OrderId { get; set; }
    public string? Reason { get; set; }
}

public class StockCommitResultDto
{
    public Guid ReservationId { get; set; }
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public int CommittedQuantity { get; set; }
    public int RemainingAvailableQuantity { get; set; }
    public DateTime CommittedAt { get; set; }
}

public class DeductStockRequestDto
{
    public Guid ProductId { get; set; }
    public Guid? WarehouseId { get; set; }
    public int Quantity { get; set; }
    public Guid? OrderId { get; set; }
    public string? Reference { get; set; }
    public string? Reason { get; set; }
}

public class StockDeductionResultDto
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public int DeductedQuantity { get; set; }
    public int RemainingAvailableQuantity { get; set; }
    public DateTime DeductedAt { get; set; }
}