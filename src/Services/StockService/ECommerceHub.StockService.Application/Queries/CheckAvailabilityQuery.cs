using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Application.Interfaces;
using MediatR;

namespace ECommerceHub.StockService.Application.Queries;

public class CheckAvailabilityQuery : IRequest<List<StockAvailabilityDto>>
{
    public List<StockCheckItemDto> Items { get; set; } = new();
    public Guid? PreferredWarehouseId { get; set; }
}

public class CheckAvailabilityQueryHandler : IRequestHandler<CheckAvailabilityQuery, List<StockAvailabilityDto>>
{
    private readonly IStockService _stockService;

    public CheckAvailabilityQueryHandler(IStockService stockService)
    {
        _stockService = stockService;
    }

    public async Task<List<StockAvailabilityDto>> Handle(CheckAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var availabilityRequest = new CheckAvailabilityRequestDto
        {
            Items = request.Items,
            PreferredWarehouseId = request.PreferredWarehouseId
        };

        return await _stockService.CheckAvailabilityAsync(availabilityRequest, cancellationToken);
    }
}

public class GetLowStockQuery : IRequest<List<StockItemDto>>
{
    public Guid? WarehouseId { get; set; }
}

public class GetLowStockQueryHandler : IRequestHandler<GetLowStockQuery, List<StockItemDto>>
{
    private readonly IStockService _stockService;

    public GetLowStockQueryHandler(IStockService stockService)
    {
        _stockService = stockService;
    }

    public async Task<List<StockItemDto>> Handle(GetLowStockQuery request, CancellationToken cancellationToken)
    {
        return await _stockService.GetLowStockItemsAsync(request.WarehouseId, cancellationToken);
    }
}

public class GetActiveReservationsQuery : IRequest<List<StockReservationDto>>
{
    public Guid? OrderId { get; set; }
    public Guid? ProductId { get; set; }
}

public class GetActiveReservationsQueryHandler : IRequestHandler<GetActiveReservationsQuery, List<StockReservationDto>>
{
    private readonly IStockService _stockService;

    public GetActiveReservationsQueryHandler(IStockService stockService)
    {
        _stockService = stockService;
    }

    public async Task<List<StockReservationDto>> Handle(GetActiveReservationsQuery request, CancellationToken cancellationToken)
    {
        return await _stockService.GetActiveReservationsAsync(request.OrderId, request.ProductId, cancellationToken);
    }
}

public class GetStockMovementsQuery : IRequest<List<StockMovementDto>>
{
    public Guid? ProductId { get; set; }
    public Guid? WarehouseId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class GetStockMovementsQueryHandler : IRequestHandler<GetStockMovementsQuery, List<StockMovementDto>>
{
    private readonly IStockService _stockService;

    public GetStockMovementsQueryHandler(IStockService stockService)
    {
        _stockService = stockService;
    }

    public async Task<List<StockMovementDto>> Handle(GetStockMovementsQuery request, CancellationToken cancellationToken)
    {
        return await _stockService.GetStockMovementsAsync(
            request.ProductId,
            request.WarehouseId,
            request.StartDate,
            request.EndDate,
            request.PageNumber,
            request.PageSize,
            cancellationToken);
    }
}