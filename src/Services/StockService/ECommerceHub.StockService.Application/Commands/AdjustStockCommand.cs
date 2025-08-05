using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Application.Commands;

public class AdjustStockCommand : IRequest<StockItemDto>
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public int NewQuantity { get; set; }
    public string? Reference { get; set; }
    public string? Reason { get; set; }
}

public class AdjustStockCommandHandler : IRequestHandler<AdjustStockCommand, StockItemDto>
{
    private readonly IStockService _stockService;
    private readonly ILogger<AdjustStockCommandHandler> _logger;

    public AdjustStockCommandHandler(
        IStockService stockService,
        ILogger<AdjustStockCommandHandler> logger)
    {
        _stockService = stockService;
        _logger = logger;
    }

    public async Task<StockItemDto> Handle(AdjustStockCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Adjusting stock for Product {ProductId} in Warehouse {WarehouseId} to {NewQuantity}. Reason: {Reason}",
            request.ProductId, request.WarehouseId, request.NewQuantity, request.Reason);

        var adjustmentRequest = new StockAdjustmentDto
        {
            ProductId = request.ProductId,
            WarehouseId = request.WarehouseId,
            NewQuantity = request.NewQuantity,
            Reference = request.Reference,
            Reason = request.Reason
        };

        var result = await _stockService.AdjustStockAsync(adjustmentRequest, cancellationToken);

        _logger.LogInformation(
            "Stock adjusted successfully for Product {ProductId} in Warehouse {WarehouseId}",
            request.ProductId, request.WarehouseId);

        return result;
    }
}

public class ConfirmStockReservationCommand : IRequest<StockReservationDto>
{
    public Guid ReservationId { get; set; }
}

public class ConfirmStockReservationCommandHandler : IRequestHandler<ConfirmStockReservationCommand, StockReservationDto>
{
    private readonly IStockService _stockService;
    private readonly ILogger<ConfirmStockReservationCommandHandler> _logger;

    public ConfirmStockReservationCommandHandler(
        IStockService stockService,
        ILogger<ConfirmStockReservationCommandHandler> logger)
    {
        _stockService = stockService;
        _logger = logger;
    }

    public async Task<StockReservationDto> Handle(ConfirmStockReservationCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Confirming stock reservation {ReservationId}",
            request.ReservationId);

        var result = await _stockService.ConfirmReservationAsync(request.ReservationId, cancellationToken);

        _logger.LogInformation(
            "Stock reservation confirmed successfully. Reservation ID: {ReservationId}",
            result.Id);

        return result;
    }
}