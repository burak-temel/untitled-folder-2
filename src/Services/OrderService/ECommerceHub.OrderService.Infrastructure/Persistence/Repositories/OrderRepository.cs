using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.Shared.Common.Models;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace ECommerceHub.OrderService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for Order entity
/// </summary>
public class OrderRepository : Repository<Order>, IOrderRepository
{
    private readonly OrderDbContext _orderDbContext;

    public OrderRepository(OrderDbContext context, ILogger<Repository<Order>> logger)
        : base(context, logger)
    {
        _orderDbContext = context;
    }

    public async Task<IReadOnlyList<Order>> GetOrdersByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting orders for customer {CustomerId}", customerId);
        
        return await _orderDbContext.Orders
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Order>> GetOrdersByCustomerPagedAsync(Guid customerId, PaginationParameters parameters, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting paged orders for customer {CustomerId}", customerId);
        
        return await GetPagedAsync(o => o.CustomerId == customerId, parameters, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetOrdersByStatusAsync(OrderStatus status, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting orders with status {Status}", status);
        
        return await _orderDbContext.Orders
            .Where(o => o.Status == status)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetOrdersByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting orders between {StartDate} and {EndDate}", startDate, endDate);
        
        return await _orderDbContext.Orders
            .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<Order?> GetOrderByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order by order number {OrderNumber}", orderNumber);
        
        return await _orderDbContext.Orders
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);
    }

    public async Task<Order?> GetOrderWithItemsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order with items for ID {OrderId}", orderId);
        
        return await _orderDbContext.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetPendingOrdersOlderThanAsync(int hours, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting pending orders older than {Hours} hours", hours);
        
        var cutoffTime = DateTime.UtcNow.AddHours(-hours);
        
        return await _orderDbContext.Orders
            .Where(o => o.Status == OrderStatus.Pending && o.OrderDate < cutoffTime)
            .OrderBy(o => o.OrderDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderSummaryStatistics> GetCustomerOrderStatisticsAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order statistics for customer {CustomerId}", customerId);
        
        var orders = await _orderDbContext.Orders
            .Where(o => o.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        return CalculateOrderStatistics(orders);
    }

    public async Task<OrderSummaryStatistics> GetOrderStatisticsByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order statistics between {StartDate} and {EndDate}", startDate, endDate);
        
        var orders = await _orderDbContext.Orders
            .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
            .ToListAsync(cancellationToken);

        return CalculateOrderStatistics(orders);
    }

    protected override IQueryable<Order> ApplySearchFilter(IQueryable<Order> query, string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return query;

        searchTerm = searchTerm.ToLower();

        return query.Where(o =>
            o.OrderNumber.ToLower().Contains(searchTerm) ||
            o.CustomerInfo.FirstName.ToLower().Contains(searchTerm) ||
            o.CustomerInfo.LastName.ToLower().Contains(searchTerm) ||
            o.CustomerInfo.Email.ToLower().Contains(searchTerm) ||
            (o.TrackingNumber != null && o.TrackingNumber.ToLower().Contains(searchTerm)));
    }

    public async Task<Order?> GetByIdWithItemsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await GetOrderWithItemsAsync(orderId, cancellationToken);
    }

    public async Task<(List<Order> Orders, int TotalCount)> GetOrdersPagedAsync(
        int page,
        int pageSize,
        OrderStatus? status = null,
        PaymentStatus? paymentStatus = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? searchTerm = null,
        string sortBy = "OrderDate",
        string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting paged orders - Page: {Page}, Size: {PageSize}", page, pageSize);
        
        var query = _orderDbContext.Orders
            .Include(o => o.OrderItems)
            .AsQueryable();

        // Apply filters
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (paymentStatus.HasValue)
            query = query.Where(o => o.PaymentStatus == paymentStatus.Value);

        if (fromDate.HasValue)
            query = query.Where(o => o.OrderDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(o => o.OrderDate <= toDate.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = ApplySearchFilter(query, searchTerm);

        // Get total count
        var totalCount = await query.CountAsync(cancellationToken);

        // Apply sorting
        query = ApplySorting(query, sortBy, sortDirection);

        // Apply pagination
        var orders = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (orders, totalCount);
    }

    public async Task<(List<Order> Orders, int TotalCount)> GetCustomerOrdersPagedAsync(
        Guid customerId,
        int page,
        int pageSize,
        OrderStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string sortBy = "OrderDate",
        string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting paged customer orders - CustomerId: {CustomerId}, Page: {Page}, Size: {PageSize}", customerId, page, pageSize);
        
        var query = _orderDbContext.Orders
            .Include(o => o.OrderItems)
            .Where(o => o.CustomerId == customerId)
            .AsQueryable();

        // Apply filters
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(o => o.OrderDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(o => o.OrderDate <= toDate.Value);

        // Get total count
        var totalCount = await query.CountAsync(cancellationToken);

        // Apply sorting
        query = ApplySorting(query, sortBy, sortDirection);

        // Apply pagination
        var orders = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (orders, totalCount);
    }

    public async Task<object> GetOrderStatisticsAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? customerId = null,
        CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting order statistics");
        
        var query = _orderDbContext.Orders.AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(o => o.OrderDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(o => o.OrderDate <= toDate.Value);

        if (customerId.HasValue)
            query = query.Where(o => o.CustomerId == customerId.Value);

        var orders = await query.ToListAsync(cancellationToken);
        var statistics = CalculateOrderStatistics(orders);

        return new
        {
            statistics.TotalOrders,
            statistics.TotalAmount,
            statistics.Currency,
            statistics.PendingOrders,
            statistics.ConfirmedOrders,
            statistics.ShippedOrders,
            statistics.DeliveredOrders,
            statistics.CancelledOrders,
            AverageOrderValue = statistics.TotalOrders > 0 ? statistics.TotalAmount / statistics.TotalOrders : 0,
            DateRange = new { From = fromDate, To = toDate },
            CustomerId = customerId
        };
    }

    private IQueryable<Order> ApplySorting(IQueryable<Order> query, string sortBy, string sortDirection)
    {
        var isDescending = sortDirection.ToLower() == "desc";

        return sortBy.ToLower() switch
        {
            "orderdate" => isDescending ? query.OrderByDescending(o => o.OrderDate) : query.OrderBy(o => o.OrderDate),
            "totalamount" => isDescending ? query.OrderByDescending(o => o.TotalAmount.Amount) : query.OrderBy(o => o.TotalAmount.Amount),
            "status" => isDescending ? query.OrderByDescending(o => o.Status) : query.OrderBy(o => o.Status),
            "ordernumber" => isDescending ? query.OrderByDescending(o => o.OrderNumber) : query.OrderBy(o => o.OrderNumber),
            _ => isDescending ? query.OrderByDescending(o => o.OrderDate) : query.OrderBy(o => o.OrderDate)
        };
    }

    private static OrderSummaryStatistics CalculateOrderStatistics(List<Order> orders)
    {
        if (!orders.Any())
        {
            return new OrderSummaryStatistics();
        }

        var totalAmount = orders.Sum(o => o.TotalAmount.Amount);
        var currency = orders.First().TotalAmount.Currency;

        return new OrderSummaryStatistics
        {
            TotalOrders = orders.Count,
            TotalAmount = totalAmount,
            Currency = currency,
            PendingOrders = orders.Count(o => o.Status == OrderStatus.Pending),
            ConfirmedOrders = orders.Count(o => o.Status == OrderStatus.Confirmed),
            ShippedOrders = orders.Count(o => o.Status == OrderStatus.Shipped),
            DeliveredOrders = orders.Count(o => o.Status == OrderStatus.Delivered),
            CancelledOrders = orders.Count(o => o.Status == OrderStatus.Cancelled)
        };
    }
}