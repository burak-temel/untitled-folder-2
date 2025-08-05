using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.Shared.Common.Models;
using ECommerceHub.Shared.Infrastructure.Persistence;

namespace ECommerceHub.OrderService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository interface for Order entity operations
/// </summary>
public interface IOrderRepository : IRepository<Order>
{
    /// <summary>
    /// Gets order by ID with items included
    /// </summary>
    Task<Order?> GetByIdWithItemsAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets orders with pagination and filtering
    /// </summary>
    Task<(List<Order> Orders, int TotalCount)> GetOrdersPagedAsync(
        int page,
        int pageSize,
        OrderStatus? status = null,
        PaymentStatus? paymentStatus = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        string sortBy = "OrderDate",
        string sortDirection = "desc",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets customer orders with pagination and filtering
    /// </summary>
    Task<(List<Order> Orders, int TotalCount)> GetCustomerOrdersPagedAsync(
        Guid customerId,
        int page,
        int pageSize,
        OrderStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string sortBy = "OrderDate",
        string sortDirection = "desc",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order statistics
    /// </summary>
    Task<object> GetOrderStatisticsAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? customerId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets orders by customer ID
    /// </summary>
    Task<IReadOnlyList<Order>> GetOrdersByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets paged orders by customer ID
    /// </summary>
    Task<PagedResult<Order>> GetOrdersByCustomerPagedAsync(Guid customerId, PaginationParameters parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets orders by status
    /// </summary>
    Task<IReadOnlyList<Order>> GetOrdersByStatusAsync(OrderStatus status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets orders by date range
    /// </summary>
    Task<IReadOnlyList<Order>> GetOrdersByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order by order number
    /// </summary>
    Task<Order?> GetOrderByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order with items by ID
    /// </summary>
    Task<Order?> GetOrderWithItemsAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets pending orders older than specified hours
    /// </summary>
    Task<IReadOnlyList<Order>> GetPendingOrdersOlderThanAsync(int hours, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order summary statistics for a customer
    /// </summary>
    Task<OrderSummaryStatistics> GetCustomerOrderStatisticsAsync(Guid customerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets order summary statistics for a date range
    /// </summary>
    Task<OrderSummaryStatistics> GetOrderStatisticsByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// Order summary statistics
/// </summary>
public class OrderSummaryStatistics
{
    public int TotalOrders { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public int PendingOrders { get; set; }
    public int ConfirmedOrders { get; set; }
    public int ShippedOrders { get; set; }
    public int DeliveredOrders { get; set; }
    public int CancelledOrders { get; set; }
}