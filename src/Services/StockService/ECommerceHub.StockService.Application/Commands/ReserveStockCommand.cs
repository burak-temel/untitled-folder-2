using ECommerceHub.Shared.Common.Models;
using ECommerceHub.StockService.Application.DTOs;
using MediatR;

namespace ECommerceHub.StockService.Application.Commands;

public class ReserveStockCommand : IRequest<ApiResponse<StockReservationDto>>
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