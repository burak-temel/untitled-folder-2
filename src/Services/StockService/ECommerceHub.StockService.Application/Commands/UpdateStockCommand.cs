using ECommerceHub.Shared.Common.Models;
using ECommerceHub.StockService.Application.Queries;
using MediatR;

namespace ECommerceHub.StockService.Application.Commands;

public class UpdateStockCommand : IRequest<ApiResponse<ProductDto>>
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public string Operation { get; set; } = "add"; // add, remove
}