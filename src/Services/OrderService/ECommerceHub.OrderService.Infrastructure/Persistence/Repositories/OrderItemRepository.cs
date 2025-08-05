using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.OrderService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for OrderItem entity
/// </summary>
public class OrderItemRepository : Repository<OrderItem>, IOrderItemRepository
{
    private readonly OrderDbContext _orderDbContext;

    public OrderItemRepository(OrderDbContext context, ILogger<Repository<OrderItem>> logger)
        : base(context, logger)
    {
        _orderDbContext = context;
    }

    public async Task<IReadOnlyList<OrderItem>> GetOrderItemsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order items for order {OrderId}", orderId);
        
        return await _orderDbContext.OrderItems
            .Where(oi => EF.Property<Guid>(oi, "OrderId") == orderId)
            .OrderBy(oi => oi.ProductName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderItem>> GetOrderItemsByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order items for product {ProductId}", productId);
        
        return await _orderDbContext.OrderItems
            .Where(oi => oi.ProductId == productId)
            .OrderByDescending(oi => oi.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderItem>> GetOrderItemsByProductIdAndDateRangeAsync(Guid productId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order items for product {ProductId} between {StartDate} and {EndDate}", productId, startDate, endDate);
        
        return await _orderDbContext.OrderItems
            .Where(oi => oi.ProductId == productId && 
                        oi.CreatedAt >= startDate && 
                        oi.CreatedAt <= endDate)
            .OrderByDescending(oi => oi.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductSalesSummary>> GetTopSellingProductsAsync(int topCount, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting top {TopCount} selling products", topCount);
        
        var query = _orderDbContext.OrderItems.AsQueryable();

        if (startDate.HasValue)
        {
            query = query.Where(oi => oi.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(oi => oi.CreatedAt <= endDate.Value);
        }

        var results = await query
            .GroupBy(oi => new { oi.ProductId, oi.ProductName })
            .Select(g => new ProductSalesSummary
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                TotalQuantitySold = g.Sum(oi => oi.Quantity),
                TotalRevenue = g.Sum(oi => oi.TotalPrice.Amount),
                Currency = g.First().UnitPrice.Currency,
                TotalOrders = g.Count(),
                AverageOrderValue = g.Average(oi => oi.TotalPrice.Amount)
            })
            .OrderByDescending(ps => ps.TotalQuantitySold)
            .Take(topCount)
            .ToListAsync(cancellationToken);

        return results;
    }

    public async Task<ProductSalesSummary?> GetProductSalesStatisticsAsync(Guid productId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting sales statistics for product {ProductId}", productId);
        
        var query = _orderDbContext.OrderItems
            .Where(oi => oi.ProductId == productId);

        if (startDate.HasValue)
        {
            query = query.Where(oi => oi.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(oi => oi.CreatedAt <= endDate.Value);
        }

        var result = await query
            .GroupBy(oi => new { oi.ProductId, oi.ProductName })
            .Select(g => new ProductSalesSummary
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                TotalQuantitySold = g.Sum(oi => oi.Quantity),
                TotalRevenue = g.Sum(oi => oi.TotalPrice.Amount),
                Currency = g.First().UnitPrice.Currency,
                TotalOrders = g.Count(),
                AverageOrderValue = g.Average(oi => oi.TotalPrice.Amount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return result;
    }

    protected override IQueryable<OrderItem> ApplySearchFilter(IQueryable<OrderItem> query, string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return query;

        searchTerm = searchTerm.ToLower();

        return query.Where(oi =>
            oi.ProductName.ToLower().Contains(searchTerm) ||
            (oi.ProductSku != null && oi.ProductSku.ToLower().Contains(searchTerm)));
    }
}