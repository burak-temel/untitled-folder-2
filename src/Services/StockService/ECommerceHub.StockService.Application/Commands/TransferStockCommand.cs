using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Application.Commands;

public class TransferStockCommand : IRequest<(StockItemDto SourceStock, StockItemDto DestinationStock)>
{
    public Guid ProductId { get; set; }
    public Guid SourceWarehouseId { get; set; }
    public Guid DestinationWarehouseId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class TransferStockCommandHandler : IRequestHandler<TransferStockCommand, (StockItemDto SourceStock, StockItemDto DestinationStock)>
{
    private readonly IStockService _stockService;
    private readonly ILogger<TransferStockCommandHandler> _logger;

    public TransferStockCommandHandler(
        IStockService stockService,
        ILogger<TransferStockCommandHandler> logger)
    {
        _stockService = stockService;
        _logger = logger;
    }

    public async Task<(StockItemDto SourceStock, StockItemDto DestinationStock)> Handle(TransferStockCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Transferring {Quantity} units of Product {ProductId} from Warehouse {SourceWarehouseId} to Warehouse {DestinationWarehouseId}",
            request.Quantity, request.ProductId, request.SourceWarehouseId, request.DestinationWarehouseId);

        var result = await _stockService.TransferStockAsync(
            request.ProductId,
            request.SourceWarehouseId,
            request.DestinationWarehouseId,
            request.Quantity,
            request.Reference,
            request.Notes,
            cancellationToken);

        _logger.LogInformation(
            "Stock transfer completed successfully for Product {ProductId}",
            request.ProductId);

        return result;
    }
}

public class AddStockCommand : IRequest<StockItemDto>
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class AddStockCommandHandler : IRequestHandler<AddStockCommand, StockItemDto>
{
    private readonly IStockService _stockService;
    private readonly ILogger<AddStockCommandHandler> _logger;

    public AddStockCommandHandler(
        IStockService stockService,
        ILogger<AddStockCommandHandler> logger)
    {
        _stockService = stockService;
        _logger = logger;
    }

    public async Task<StockItemDto> Handle(AddStockCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Adding {Quantity} units to Product {ProductId} in Warehouse {WarehouseId}",
            request.Quantity, request.ProductId, request.WarehouseId);

        var result = await _stockService.AddStockAsync(
            request.ProductId,
            request.WarehouseId,
            request.Quantity,
            request.Reference,
            request.Notes,
            cancellationToken);

        _logger.LogInformation(
            "Stock added successfully for Product {ProductId} in Warehouse {WarehouseId}",
            request.ProductId, request.WarehouseId);

        return result;
    }
}

public class RemoveStockCommand : IRequest<StockItemDto>
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class RemoveStockCommandHandler : IRequestHandler<RemoveStockCommand, StockItemDto>
{
    private readonly IStockService _stockService;
    private readonly ILogger<RemoveStockCommandHandler> _logger;

    public RemoveStockCommandHandler(
        IStockService stockService,
        ILogger<RemoveStockCommandHandler> logger)
    {
        _stockService = stockService;
        _logger = logger;
    }

    public async Task<StockItemDto> Handle(RemoveStockCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Removing {Quantity} units from Product {ProductId} in Warehouse {WarehouseId}",
            request.Quantity, request.ProductId, request.WarehouseId);

        var result = await _stockService.RemoveStockAsync(
            request.ProductId,
            request.WarehouseId,
            request.Quantity,
            request.Reference,
            request.Notes,
            cancellationToken);

        _logger.LogInformation(
            "Stock removed successfully for Product {ProductId} in Warehouse {WarehouseId}",
            request.ProductId, request.WarehouseId);

        return result;
    }
}