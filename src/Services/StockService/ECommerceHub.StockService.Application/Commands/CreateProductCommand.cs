using ECommerceHub.Shared.Common.Models;
using ECommerceHub.StockService.Application.Queries;
using MediatR;

namespace ECommerceHub.StockService.Application.Commands;

public class CreateProductCommand : IRequest<ApiResponse<ProductDto>>
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int InitialStock { get; set; }
}