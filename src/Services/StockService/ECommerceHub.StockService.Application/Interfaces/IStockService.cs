using ECommerceHub.StockService.Application.DTOs;

namespace ECommerceHub.StockService.Application.Interfaces;

public interface IStockService
{
    // Stock Level Operations
    Task<StockLevelDto?> GetStockLevelAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<StockItemDto?> GetStockItemAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
    Task<List<StockItemDto>> GetWarehouseStockAsync(Guid warehouseId, CancellationToken cancellationToken = default);
    Task<List<StockItemDto>> GetLowStockItemsAsync(Guid? warehouseId = null, CancellationToken cancellationToken = default);

    // Stock Availability Operations
    Task<List<StockAvailabilityDto>> CheckAvailabilityAsync(CheckAvailabilityRequestDto request, CancellationToken cancellationToken = default);
    Task<bool> IsAvailableAsync(Guid productId, int quantity, Guid? warehouseId = null, CancellationToken cancellationToken = default);

    // Stock Adjustment Operations
    Task<StockItemDto> AdjustStockAsync(StockAdjustmentDto request, CancellationToken cancellationToken = default);
    Task<StockItemDto> AddStockAsync(Guid productId, Guid warehouseId, int quantity, string? reference = null, string? notes = null, CancellationToken cancellationToken = default);
    Task<StockItemDto> RemoveStockAsync(Guid productId, Guid warehouseId, int quantity, string? reference = null, string? notes = null, CancellationToken cancellationToken = default);

    // Stock Reservation Operations
    Task<StockReservationDto> ReserveStockAsync(ReserveStockRequestDto request, CancellationToken cancellationToken = default);
    Task<StockReservationDto> ReleaseReservationAsync(ReleaseStockRequestDto request, CancellationToken cancellationToken = default);
    Task<StockReservationDto> ConfirmReservationAsync(Guid reservationId, CancellationToken cancellationToken = default);
    Task<List<StockReservationDto>> GetActiveReservationsAsync(Guid? orderId = null, Guid? productId = null, CancellationToken cancellationToken = default);
    Task<List<StockReservationDto>> GetExpiringReservationsAsync(TimeSpan threshold, CancellationToken cancellationToken = default);
    Task<StockCommitResultDto> CommitReservationAsync(CommitStockReservationRequestDto request, CancellationToken cancellationToken = default);
    Task<List<StockReservationDto>> GetReservationsByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    // Stock Deduction Operations
    Task<StockDeductionResultDto> DeductStockAsync(DeductStockRequestDto request, CancellationToken cancellationToken = default);

    // Stock Transfer Operations
    Task<(StockItemDto SourceStock, StockItemDto DestinationStock)> TransferStockAsync(
        Guid productId, 
        Guid sourceWarehouseId, 
        Guid destinationWarehouseId, 
        int quantity, 
        string? reference = null, 
        string? notes = null, 
        CancellationToken cancellationToken = default);

    // Stock Movement History
    Task<List<StockMovementDto>> GetStockMovementsAsync(
        Guid? productId = null,
        Guid? warehouseId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    // Cleanup Operations
    Task<int> CleanupExpiredReservationsAsync(CancellationToken cancellationToken = default);
    Task<List<StockReservationDto>> GetExpiredReservationsAsync(CancellationToken cancellationToken = default);

    // Stock Take Operations
    Task<StockItemDto> RecordStockTakeAsync(Guid productId, Guid warehouseId, int actualQuantity, string? reference = null, CancellationToken cancellationToken = default);
}