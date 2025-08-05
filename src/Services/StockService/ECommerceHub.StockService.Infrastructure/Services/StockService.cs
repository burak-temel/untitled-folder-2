using AutoMapper;
using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;
using ECommerceHub.StockService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Polly;

namespace ECommerceHub.StockService.Infrastructure.Services;

public class StockService : IStockService
{
    private readonly StockDbContext _context;
    private readonly IDistributedLockService _lockService;
    private readonly IMapper _mapper;
    private readonly ILogger<StockService> _logger;
    private readonly IAsyncPolicy _retryPolicy;

    public StockService(
        StockDbContext context,
        IDistributedLockService lockService,
        IMapper mapper,
        ILogger<StockService> logger)
    {
        _context = context;
        _lockService = lockService;
        _mapper = mapper;
        _logger = logger;
        
        // Configure retry policy for concurrency conflicts
        _retryPolicy = Policy
            .Handle<DbUpdateConcurrencyException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromMilliseconds(Math.Pow(2, retryAttempt) * 100),
                onRetry: (outcome, duration, retryCount, context) =>
                {
                    _logger.LogWarning("Retrying stock operation due to concurrency conflict. Attempt {RetryCount} in {Duration}ms", 
                        retryCount, duration.TotalMilliseconds);
                });
    }

    public async Task<StockLevelDto?> GetStockLevelAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting stock level for product {ProductId}", productId);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .ThenInclude(si => si.Warehouse)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product == null)
        {
            _logger.LogWarning("Product {ProductId} not found", productId);
            return null;
        }

        var stockLevel = new StockLevelDto
        {
            ProductId = product.Id,
            ProductName = product.Name,
            ProductSKU = product.SKU,
            TotalAvailable = product.StockItems.Sum(si => si.QuantityAvailable),
            TotalReserved = product.StockItems.Sum(si => si.QuantityReserved),
            TotalQuantity = product.StockItems.Sum(si => si.TotalQuantity),
            WarehouseStocks = _mapper.Map<List<WarehouseStockDto>>(product.StockItems)
        };

        return stockLevel;
    }

    public async Task<StockItemDto?> GetStockItemAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting stock item for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);

        var stockItem = await _context.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .FirstOrDefaultAsync(si => si.ProductId == productId && si.WarehouseId == warehouseId, cancellationToken);

        return stockItem == null ? null : _mapper.Map<StockItemDto>(stockItem);
    }

    public async Task<List<StockItemDto>> GetWarehouseStockAsync(Guid warehouseId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting warehouse stock for warehouse {WarehouseId}", warehouseId);

        var stockItems = await _context.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .Where(si => si.WarehouseId == warehouseId)
            .OrderBy(si => si.Product.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<StockItemDto>>(stockItems);
    }

    public async Task<List<StockItemDto>> GetLowStockItemsAsync(Guid? warehouseId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting low stock items for warehouse {WarehouseId}", warehouseId);

        var query = _context.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .Where(si => si.QuantityAvailable <= si.ReorderLevel);

        if (warehouseId.HasValue)
        {
            query = query.Where(si => si.WarehouseId == warehouseId.Value);
        }

        var stockItems = await query
            .OrderBy(si => si.QuantityAvailable)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<StockItemDto>>(stockItems);
    }

    public async Task<List<StockAvailabilityDto>> CheckAvailabilityAsync(CheckAvailabilityRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Checking availability for {ItemCount} items", request.Items.Count);

        var productIds = request.Items.Select(i => i.ProductId).ToList();
        var availabilities = new List<StockAvailabilityDto>();

        var stockItems = await _context.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .Where(si => productIds.Contains(si.ProductId))
            .ToListAsync(cancellationToken);

        foreach (var item in request.Items)
        {
            var productStockItems = stockItems.Where(si => si.ProductId == item.ProductId).ToList();
            var totalAvailable = productStockItems.Sum(si => si.QuantityAvailable);
            
            var product = productStockItems.FirstOrDefault()?.Product;
            var availability = new StockAvailabilityDto
            {
                ProductId = item.ProductId,
                ProductSKU = product?.SKU ?? "Unknown",
                RequestedQuantity = item.Quantity,
                AvailableQuantity = totalAvailable,
                IsAvailable = totalAvailable >= item.Quantity,
                PreferredWarehouseId = request.PreferredWarehouseId,
                WarehouseAvailability = productStockItems.Select(si => new WarehouseAvailabilityDto
                {
                    WarehouseId = si.WarehouseId,
                    WarehouseName = si.Warehouse.Name,
                    AvailableQuantity = si.QuantityAvailable,
                    CanFulfill = si.QuantityAvailable >= item.Quantity
                }).ToList()
            };

            availabilities.Add(availability);
        }

        return availabilities;
    }

    public async Task<bool> IsAvailableAsync(Guid productId, int quantity, Guid? warehouseId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Checking if {Quantity} units of product {ProductId} is available in warehouse {WarehouseId}", 
            quantity, productId, warehouseId);

        var query = _context.StockItems.Where(si => si.ProductId == productId);
        
        if (warehouseId.HasValue)
        {
            query = query.Where(si => si.WarehouseId == warehouseId.Value);
        }

        var totalAvailable = await query.SumAsync(si => si.QuantityAvailable, cancellationToken);
        return totalAvailable >= quantity;
    }

    public async Task<StockItemDto> AdjustStockAsync(StockAdjustmentDto request, CancellationToken cancellationToken = default)
    {
        var lockKey = $"stock:{request.ProductId}:{request.WarehouseId}";
        
        return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Adjusting stock for product {ProductId} in warehouse {WarehouseId} to {NewQuantity}", 
                    request.ProductId, request.WarehouseId, request.NewQuantity);

                var stockItem = await _context.StockItems
                    .Include(si => si.Product)
                    .Include(si => si.Warehouse)
                    .FirstOrDefaultAsync(si => si.ProductId == request.ProductId && si.WarehouseId == request.WarehouseId, cancellationToken);

                if (stockItem == null)
                {
                    throw new InvalidOperationException($"Stock item not found for product {request.ProductId} in warehouse {request.WarehouseId}");
                }

                stockItem.AdjustStock(request.NewQuantity, request.Reference, request.Reason);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Stock adjusted successfully for product {ProductId} in warehouse {WarehouseId}", 
                    request.ProductId, request.WarehouseId);

                return _mapper.Map<StockItemDto>(stockItem);
            });
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }

    public async Task<StockItemDto> AddStockAsync(Guid productId, Guid warehouseId, int quantity, string? reference = null, string? notes = null, CancellationToken cancellationToken = default)
    {
        var lockKey = $"stock:{productId}:{warehouseId}";
        
        return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Adding {Quantity} units to product {ProductId} in warehouse {WarehouseId}", 
                    quantity, productId, warehouseId);

                var stockItem = await GetOrCreateStockItemAsync(productId, warehouseId, cancellationToken);
                stockItem.AddStock(quantity, reference, notes);
                
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Added {Quantity} units to product {ProductId} in warehouse {WarehouseId}", 
                    quantity, productId, warehouseId);

                return _mapper.Map<StockItemDto>(stockItem);
            });
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }

    public async Task<StockItemDto> RemoveStockAsync(Guid productId, Guid warehouseId, int quantity, string? reference = null, string? notes = null, CancellationToken cancellationToken = default)
    {
        var lockKey = $"stock:{productId}:{warehouseId}";
        
        return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Removing {Quantity} units from product {ProductId} in warehouse {WarehouseId}", 
                    quantity, productId, warehouseId);

                var stockItem = await _context.StockItems
                    .Include(si => si.Product)
                    .Include(si => si.Warehouse)
                    .FirstOrDefaultAsync(si => si.ProductId == productId && si.WarehouseId == warehouseId, cancellationToken);

                if (stockItem == null)
                {
                    throw new InvalidOperationException($"Stock item not found for product {productId} in warehouse {warehouseId}");
                }

                stockItem.RemoveStock(quantity, reference, notes);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Removed {Quantity} units from product {ProductId} in warehouse {WarehouseId}", 
                    quantity, productId, warehouseId);

                return _mapper.Map<StockItemDto>(stockItem);
            });
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }

    public async Task<StockReservationDto> ReserveStockAsync(ReserveStockRequestDto request, CancellationToken cancellationToken = default)
    {
        var lockKey = $"stock:{request.ProductId}:{request.WarehouseId}";
        
        return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Reserving {Quantity} units of product {ProductId} in warehouse {WarehouseId} for order {OrderId}", 
                    request.Quantity, request.ProductId, request.WarehouseId, request.OrderId);

                var stockItem = await _context.StockItems
                    .Include(si => si.Product)
                    .Include(si => si.Warehouse)
                    .FirstOrDefaultAsync(si => si.ProductId == request.ProductId && si.WarehouseId == request.WarehouseId, cancellationToken);

                if (stockItem == null)
                {
                    throw new InvalidOperationException($"Stock item not found for product {request.ProductId} in warehouse {request.WarehouseId}");
                }

                // Reserve the stock
                stockItem.ReserveStock(request.Quantity, request.Reference);

                // Create reservation record
                var reservation = new StockReservation(
                    request.ProductId,
                    request.WarehouseId,
                    request.OrderId,
                    request.Quantity,
                    TimeSpan.FromMinutes(request.ExpirationMinutes),
                    request.OrderLineItemId,
                    request.Reference,
                    request.Reason);

                _context.StockReservations.Add(reservation);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Reserved {Quantity} units of product {ProductId} for order {OrderId}. Reservation ID: {ReservationId}", 
                    request.Quantity, request.ProductId, request.OrderId, reservation.Id);

                // Load navigation properties for mapping
                await _context.Entry(reservation)
                    .Reference(r => r.Product)
                    .LoadAsync(cancellationToken);
                await _context.Entry(reservation)
                    .Reference(r => r.Warehouse)
                    .LoadAsync(cancellationToken);

                return _mapper.Map<StockReservationDto>(reservation);
            });
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }

    public async Task<StockReservationDto> ReleaseReservationAsync(ReleaseStockRequestDto request, CancellationToken cancellationToken = default)
    {
        return await _retryPolicy.ExecuteAsync(async () =>
        {
            _logger.LogInformation("Releasing stock reservation {ReservationId}", request.ReservationId);

            var reservation = await _context.StockReservations
                .Include(r => r.Product)
                .Include(r => r.Warehouse)
                .FirstOrDefaultAsync(r => r.Id == request.ReservationId, cancellationToken);

            if (reservation == null)
            {
                throw new InvalidOperationException($"Reservation {request.ReservationId} not found");
            }

            var lockKey = $"stock:{reservation.ProductId}:{reservation.WarehouseId}";
            
            return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
            {
                var stockItem = await _context.StockItems
                    .FirstOrDefaultAsync(si => si.ProductId == reservation.ProductId && si.WarehouseId == reservation.WarehouseId, cancellationToken);

                if (stockItem == null)
                {
                    throw new InvalidOperationException($"Stock item not found for product {reservation.ProductId} in warehouse {reservation.WarehouseId}");
                }

                stockItem.ReleaseReservation(reservation.Quantity, request.ReservationId.ToString());
                reservation.Cancel(request.Reason);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Released stock reservation {ReservationId}", request.ReservationId);

                return _mapper.Map<StockReservationDto>(reservation);
            }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
        });
    }

    public async Task<StockReservationDto> ConfirmReservationAsync(Guid reservationId, CancellationToken cancellationToken = default)
    {
        return await _retryPolicy.ExecuteAsync(async () =>
        {
            _logger.LogInformation("Confirming stock reservation {ReservationId}", reservationId);

            var reservation = await _context.StockReservations
                .Include(r => r.Product)
                .Include(r => r.Warehouse)
                .FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);

            if (reservation == null)
            {
                throw new InvalidOperationException($"Reservation {reservationId} not found");
            }

            var lockKey = $"stock:{reservation.ProductId}:{reservation.WarehouseId}";
            
            return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
            {
                var stockItem = await _context.StockItems
                    .FirstOrDefaultAsync(si => si.ProductId == reservation.ProductId && si.WarehouseId == reservation.WarehouseId, cancellationToken);

                if (stockItem == null)
                {
                    throw new InvalidOperationException($"Stock item not found for product {reservation.ProductId} in warehouse {reservation.WarehouseId}");
                }

                stockItem.ConfirmSale(reservation.Quantity, reservationId.ToString());
                reservation.Confirm();

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Confirmed stock reservation {ReservationId}", reservationId);

                return _mapper.Map<StockReservationDto>(reservation);
            }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
        });
    }

    public async Task<List<StockReservationDto>> GetActiveReservationsAsync(Guid? orderId = null, Guid? productId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting active reservations for order {OrderId} and product {ProductId}", orderId, productId);

        var query = _context.StockReservations
            .Include(r => r.Product)
            .Include(r => r.Warehouse)
            .Where(r => r.Status == StockReservationStatus.Active);

        if (orderId.HasValue)
        {
            query = query.Where(r => r.OrderId == orderId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(r => r.ProductId == productId.Value);
        }

        var reservations = await query
            .OrderBy(r => r.ExpiresAt)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<StockReservationDto>>(reservations);
    }

    public async Task<List<StockReservationDto>> GetExpiringReservationsAsync(TimeSpan threshold, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting reservations expiring within {Threshold}", threshold);

        var expiryThreshold = DateTime.UtcNow.Add(threshold);

        var reservations = await _context.StockReservations
            .Include(r => r.Product)
            .Include(r => r.Warehouse)
            .Where(r => r.Status == StockReservationStatus.Active && r.ExpiresAt <= expiryThreshold)
            .OrderBy(r => r.ExpiresAt)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<StockReservationDto>>(reservations);
    }

    public async Task<(StockItemDto SourceStock, StockItemDto DestinationStock)> TransferStockAsync(
        Guid productId, 
        Guid sourceWarehouseId, 
        Guid destinationWarehouseId, 
        int quantity, 
        string? reference = null, 
        string? notes = null, 
        CancellationToken cancellationToken = default)
    {
        // Lock both warehouses in a consistent order to prevent deadlocks
        var lockKeys = new[] { $"stock:{productId}:{sourceWarehouseId}", $"stock:{productId}:{destinationWarehouseId}" }
            .OrderBy(k => k)
            .ToArray();

        return await _lockService.ExecuteWithLockAsync(lockKeys[0], async () =>
        {
            return await _lockService.ExecuteWithLockAsync(lockKeys[1], async () =>
            {
                return await _retryPolicy.ExecuteAsync(async () =>
                {
                    _logger.LogInformation("Transferring {Quantity} units of product {ProductId} from warehouse {SourceWarehouseId} to {DestinationWarehouseId}", 
                        quantity, productId, sourceWarehouseId, destinationWarehouseId);

                    var sourceStockItem = await _context.StockItems
                        .Include(si => si.Product)
                        .Include(si => si.Warehouse)
                        .FirstOrDefaultAsync(si => si.ProductId == productId && si.WarehouseId == sourceWarehouseId, cancellationToken);

                    if (sourceStockItem == null)
                    {
                        throw new InvalidOperationException($"Source stock item not found for product {productId} in warehouse {sourceWarehouseId}");
                    }

                    var destinationStockItem = await GetOrCreateStockItemAsync(productId, destinationWarehouseId, cancellationToken);

                    // Remove from source
                    sourceStockItem.RemoveStock(quantity, reference, $"Transfer to warehouse {destinationWarehouseId}: {notes}");

                    // Add to destination
                    destinationStockItem.AddStock(quantity, reference, $"Transfer from warehouse {sourceWarehouseId}: {notes}");

                    await _context.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation("Transfer completed for product {ProductId} from warehouse {SourceWarehouseId} to {DestinationWarehouseId}", 
                        productId, sourceWarehouseId, destinationWarehouseId);

                    return (_mapper.Map<StockItemDto>(sourceStockItem), _mapper.Map<StockItemDto>(destinationStockItem));
                });
            }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }

    public async Task<List<StockMovementDto>> GetStockMovementsAsync(
        Guid? productId = null,
        Guid? warehouseId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting stock movements for product {ProductId}, warehouse {WarehouseId}, date range {StartDate} - {EndDate}", 
            productId, warehouseId, startDate, endDate);

        var query = _context.StockMovements
            .Include(sm => sm.Product)
            .Include(sm => sm.Warehouse)
            .Include(sm => sm.SourceWarehouse)
            .Include(sm => sm.DestinationWarehouse)
            .AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(sm => sm.ProductId == productId.Value);
        }

        if (warehouseId.HasValue)
        {
            query = query.Where(sm => sm.WarehouseId == warehouseId.Value);
        }

        if (startDate.HasValue)
        {
            query = query.Where(sm => sm.MovementTimestamp >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(sm => sm.MovementTimestamp <= endDate.Value);
        }

        var movements = await query
            .OrderByDescending(sm => sm.MovementTimestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<StockMovementDto>>(movements);
    }

    public async Task<int> CleanupExpiredReservationsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting cleanup of expired reservations");

        var expiredReservations = await _context.StockReservations
            .Where(r => r.Status == StockReservationStatus.Active && r.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        var cleanedCount = 0;

        foreach (var reservation in expiredReservations)
        {
            try
            {
                var lockKey = $"stock:{reservation.ProductId}:{reservation.WarehouseId}";
                
                await _lockService.ExecuteWithLockAsync(lockKey, async () =>
                {
                    var stockItem = await _context.StockItems
                        .FirstOrDefaultAsync(si => si.ProductId == reservation.ProductId && si.WarehouseId == reservation.WarehouseId, cancellationToken);

                    if (stockItem != null)
                    {
                        stockItem.ReleaseReservation(reservation.Quantity, $"Expired reservation {reservation.Id}");
                        reservation.MarkAsExpired();
                        cleanedCount++;
                    }
                }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up expired reservation {ReservationId}", reservation.Id);
            }
        }

        if (cleanedCount > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Cleaned up {CleanedCount} expired reservations", cleanedCount);
        }

        return cleanedCount;
    }

    public async Task<List<StockReservationDto>> GetExpiredReservationsAsync(CancellationToken cancellationToken = default)
    {
        var expiredReservations = await _context.StockReservations
            .Include(r => r.Product)
            .Include(r => r.Warehouse)
            .Where(r => r.Status == StockReservationStatus.Active && r.ExpiresAt <= DateTime.UtcNow)
            .OrderBy(r => r.ExpiresAt)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<StockReservationDto>>(expiredReservations);
    }

    public async Task<StockItemDto> RecordStockTakeAsync(Guid productId, Guid warehouseId, int actualQuantity, string? reference = null, CancellationToken cancellationToken = default)
    {
        var lockKey = $"stock:{productId}:{warehouseId}";
        
        return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Recording stock take for product {ProductId} in warehouse {WarehouseId}. Actual quantity: {ActualQuantity}", 
                    productId, warehouseId, actualQuantity);

                var stockItem = await _context.StockItems
                    .Include(si => si.Product)
                    .Include(si => si.Warehouse)
                    .FirstOrDefaultAsync(si => si.ProductId == productId && si.WarehouseId == warehouseId, cancellationToken);

                if (stockItem == null)
                {
                    throw new InvalidOperationException($"Stock item not found for product {productId} in warehouse {warehouseId}");
                }

                stockItem.RecordStockTake(actualQuantity, reference);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Stock take recorded for product {ProductId} in warehouse {WarehouseId}", 
                    productId, warehouseId);

                return _mapper.Map<StockItemDto>(stockItem);
            });
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }

    private async Task<StockItem> GetOrCreateStockItemAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken)
    {
        var stockItem = await _context.StockItems
            .Include(si => si.Product)
            .Include(si => si.Warehouse)
            .FirstOrDefaultAsync(si => si.ProductId == productId && si.WarehouseId == warehouseId, cancellationToken);

        if (stockItem == null)
        {
            // Verify product and warehouse exist
            var productExists = await _context.Products.AnyAsync(p => p.Id == productId, cancellationToken);
            var warehouseExists = await _context.Warehouses.AnyAsync(w => w.Id == warehouseId, cancellationToken);

            if (!productExists)
            {
                throw new InvalidOperationException($"Product {productId} not found");
            }

            if (!warehouseExists)
            {
                throw new InvalidOperationException($"Warehouse {warehouseId} not found");
            }

            stockItem = new StockItem(productId, warehouseId);
            _context.StockItems.Add(stockItem);
            await _context.SaveChangesAsync(cancellationToken);

            // Reload with navigation properties
            stockItem = await _context.StockItems
                .Include(si => si.Product)
                .Include(si => si.Warehouse)
                .FirstAsync(si => si.Id == stockItem.Id, cancellationToken);
        }

        return stockItem;
    }

    public async Task<StockCommitResultDto> CommitReservationAsync(CommitStockReservationRequestDto request, CancellationToken cancellationToken = default)
    {
        var lockKey = $"reservation:{request.ReservationId}";
        
        return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Committing reservation {ReservationId} for order {OrderId}", 
                    request.ReservationId, request.OrderId);

                var reservation = await _context.StockReservations
                    .Include(r => r.Product)
                    .Include(r => r.Warehouse)
                    .FirstOrDefaultAsync(r => r.Id == request.ReservationId, cancellationToken);

                if (reservation == null)
                {
                    throw new InvalidOperationException($"Reservation {request.ReservationId} not found");
                }

                if (reservation.Status != StockReservationStatus.Active)
                {
                    throw new InvalidOperationException($"Reservation {request.ReservationId} is not active");
                }

                var stockItem = await _context.StockItems
                    .FirstOrDefaultAsync(si => si.ProductId == reservation.ProductId && si.WarehouseId == reservation.WarehouseId, cancellationToken);

                if (stockItem == null)
                {
                    throw new InvalidOperationException($"Stock item not found for product {reservation.ProductId} in warehouse {reservation.WarehouseId}");
                }

                // Commit the reservation - convert reserved to deducted
                stockItem.CommitReservation(reservation.Quantity);
                reservation.Confirm();

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Reservation {ReservationId} committed successfully", request.ReservationId);

                return new StockCommitResultDto
                {
                    ReservationId = reservation.Id,
                    ProductId = reservation.ProductId,
                    WarehouseId = reservation.WarehouseId,
                    WarehouseName = reservation.Warehouse?.Name ?? "",
                    CommittedQuantity = reservation.Quantity,
                    RemainingAvailableQuantity = stockItem.QuantityAvailable,
                    CommittedAt = DateTime.UtcNow
                };
            });
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }

    public async Task<List<StockReservationDto>> GetReservationsByOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting reservations for order {OrderId}", orderId);

        var reservations = await _context.StockReservations
            .Include(r => r.Product)
            .Include(r => r.Warehouse)
            .Where(r => r.OrderId == orderId && r.Status == StockReservationStatus.Active)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<StockReservationDto>>(reservations);
    }

    public async Task<StockDeductionResultDto> DeductStockAsync(DeductStockRequestDto request, CancellationToken cancellationToken = default)
    {
        var lockKey = $"stock:{request.ProductId}:{request.WarehouseId}";
        
        return await _lockService.ExecuteWithLockAsync(lockKey, async () =>
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Deducting {Quantity} units of product {ProductId} from warehouse {WarehouseId}", 
                    request.Quantity, request.ProductId, request.WarehouseId);

                StockItem? stockItem = null;

                if (request.WarehouseId.HasValue)
                {
                    // Specific warehouse requested
                    stockItem = await _context.StockItems
                        .Include(si => si.Warehouse)
                        .FirstOrDefaultAsync(si => si.ProductId == request.ProductId && si.WarehouseId == request.WarehouseId.Value, cancellationToken);

                    if (stockItem == null || stockItem.QuantityAvailable < request.Quantity)
                    {
                        throw new InvalidOperationException($"Insufficient stock in warehouse {request.WarehouseId}");
                    }
                }
                else
                {
                    // Find best warehouse with sufficient stock
                    stockItem = await _context.StockItems
                        .Include(si => si.Warehouse)
                        .Where(si => si.ProductId == request.ProductId && si.QuantityAvailable >= request.Quantity)
                        .OrderByDescending(si => si.QuantityAvailable)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (stockItem == null)
                    {
                        throw new InvalidOperationException($"Insufficient stock available for product {request.ProductId}");
                    }
                }

                // Deduct the stock
                stockItem.DeductStock(request.Quantity, request.Reference ?? "Direct deduction", request.Reason);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Successfully deducted {Quantity} units of product {ProductId} from warehouse {WarehouseId}", 
                    request.Quantity, request.ProductId, stockItem.WarehouseId);

                return new StockDeductionResultDto
                {
                    ProductId = request.ProductId,
                    WarehouseId = stockItem.WarehouseId,
                    WarehouseName = stockItem.Warehouse?.Name ?? "",
                    DeductedQuantity = request.Quantity,
                    RemainingAvailableQuantity = stockItem.QuantityAvailable,
                    DeductedAt = DateTime.UtcNow
                };
            });
        }, TimeSpan.FromSeconds(30), cancellationToken: cancellationToken);
    }
}