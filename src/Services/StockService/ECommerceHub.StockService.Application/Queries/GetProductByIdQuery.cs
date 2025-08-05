using ECommerceHub.Shared.Common.Models;
using MediatR;

namespace ECommerceHub.StockService.Application.Queries;

public class GetProductByIdQuery : IRequest<ApiResponse<ProductDto>>
{
    public Guid Id { get; set; }
}