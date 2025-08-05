using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Application.Interfaces;
using MediatR;

namespace ECommerceHub.StockService.Application.Queries;

public class GetStockLevelQuery : IRequest<StockLevelDto?>
{
    public Guid ProductId { get; set; }
}

public class GetStockLevelQueryHandler : IRequestHandler<GetStockLevelQuery, StockLevelDto?>
{
    private readonly IStockService _stockService;

    public GetStockLevelQueryHandler(IStockService stockService)
    {
        _stockService = stockService;
    }

    public async Task<StockLevelDto?> Handle(GetStockLevelQuery request, CancellationToken cancellationToken)
    {
        return await _stockService.GetStockLevelAsync(request.ProductId, cancellationToken);
    }
}

public class GetStockItemQuery : IRequest<StockItemDto?>
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
}

public class GetStockItemQueryHandler : IRequestHandler<GetStockItemQuery, StockItemDto?>
{
    private readonly IStockService _stockService;

    public GetStockItemQueryHandler(IStockService stockService)
    {
        _stockService = stockService;
    }

    public async Task<StockItemDto?> Handle(GetStockItemQuery request, CancellationToken cancellationToken)
    {
        return await _stockService.GetStockItemAsync(request.ProductId, request.WarehouseId, cancellationToken);
    }
}

public class GetWarehouseStockQuery : IRequest<List<StockItemDto>>
{
    public Guid WarehouseId { get; set; }
}

public class GetWarehouseStockQueryHandler : IRequestHandler<GetWarehouseStockQuery, List<StockItemDto>>
{
    private readonly IStockService _stockService;

    public GetWarehouseStockQueryHandler(IStockService stockService)
    {
        _stockService = stockService;
    }

    public async Task<List<StockItemDto>> Handle(GetWarehouseStockQuery request, CancellationToken cancellationToken)
    {
        return await _stockService.GetWarehouseStockAsync(request.WarehouseId, cancellationToken);
    }
}