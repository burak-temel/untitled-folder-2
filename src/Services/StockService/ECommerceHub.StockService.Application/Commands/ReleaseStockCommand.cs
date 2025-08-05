using ECommerceHub.Shared.Common.Models;
using ECommerceHub.StockService.Application.DTOs;
using MediatR;

namespace ECommerceHub.StockService.Application.Commands;

public class ReleaseStockCommand : IRequest<ApiResponse<StockReservationDto>>
{
    public Guid ReservationId { get; set; }
    public string? Reason { get; set; }
}