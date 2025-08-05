using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.Shared.Infrastructure.Persistence;

namespace ECommerceHub.OrderService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository interface for OrderItem entity operations
/// </summary>
public interface IOrderItemRepository : IRepository<OrderItem>
{
    /// <summary>
    /// Gets order items by order ID
    /// </summary>
    Task<IReadOnlyList<OrderItem>> GetOrderItemsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order items by product ID
    /// </summary>
    Task<IReadOnlyList<OrderItem>> GetOrderItemsByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order items by product ID within date range
    /// </summary>
    Task<IReadOnlyList<OrderItem>> GetOrderItemsByProductIdAndDateRangeAsync(Guid productId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets top selling products summary
    /// </summary>
    Task<IReadOnlyList<ProductSalesSummary>> GetTopSellingProductsAsync(int topCount, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets product sales statistics
    /// </summary>
    Task<ProductSalesSummary?> GetProductSalesStatisticsAsync(Guid productId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Product sales summary
/// </summary>
public class ProductSalesSummary
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int TotalQuantitySold { get; set; }
    public decimal TotalRevenue { get; set; }
    public string Currency { get; set; } = "USD";
    public int TotalOrders { get; set; }
    public decimal AverageOrderValue { get; set; }
}