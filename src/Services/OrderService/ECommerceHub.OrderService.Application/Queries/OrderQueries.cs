using MediatR;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.OrderService.Application.Queries;

/// <summary>
/// Query to get order by ID
/// </summary>
public class GetOrderByIdQuery : IRequest<ApiResponse<OrderDto>>
{
    /// <summary>
    /// Order ID to retrieve
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Include order items in the response
    /// </summary>
    public bool IncludeItems { get; set; } = true;

    public GetOrderByIdQuery(Guid orderId, bool includeItems = true)
    {
        OrderId = orderId;
        IncludeItems = includeItems;
    }
}

/// <summary>
/// Query to get orders with pagination and filtering
/// </summary>
public class GetOrdersQuery : IRequest<ApiResponse<PagedResult<OrderSummaryDto>>>
{
    /// <summary>
    /// Page number (1-based)
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size (number of items per page)
    /// </summary>
    public int PageSize { get; set; } = 20;

    /// <summary>
    /// Filter by order status
    /// </summary>
    public OrderStatus? Status { get; set; }

    /// <summary>
    /// Filter by payment status
    /// </summary>
    public PaymentStatus? PaymentStatus { get; set; }

    /// <summary>
    /// Filter orders from this date
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// Filter orders to this date
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Search term for order number or customer name
    /// </summary>
    public string? SearchTerm { get; set; }

    /// <summary>
    /// Sort field
    /// </summary>
    public string SortBy { get; set; } = "OrderDate";

    /// <summary>
    /// Sort direction (asc/desc)
    /// </summary>
    public string SortDirection { get; set; } = "desc";

    public GetOrdersQuery(
        int page = 1, 
        int pageSize = 20, 
        OrderStatus? status = null, 
        PaymentStatus? paymentStatus = null,
        DateTime? fromDate = null, 
        DateTime? toDate = null, 
        string? searchTerm = null,
        string sortBy = "OrderDate", 
        string sortDirection = "desc")
    {
        Page = Math.Max(1, page);
        PageSize = Math.Max(1, Math.Min(100, pageSize)); // Limit page size to 100
        Status = status;
        PaymentStatus = paymentStatus;
        FromDate = fromDate;
        ToDate = toDate;
        SearchTerm = searchTerm?.Trim();
        SortBy = sortBy;
        SortDirection = sortDirection.ToLowerInvariant();
    }
}

/// <summary>
/// Query to get orders for a specific customer
/// </summary>
public class GetCustomerOrdersQuery : IRequest<ApiResponse<PagedResult<OrderSummaryDto>>>
{
    /// <summary>
    /// Customer ID to get orders for
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Page number (1-based)
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size (number of items per page)
    /// </summary>
    public int PageSize { get; set; } = 20;

    /// <summary>
    /// Filter by order status
    /// </summary>
    public OrderStatus? Status { get; set; }

    /// <summary>
    /// Filter orders from this date
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// Filter orders to this date
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Sort field
    /// </summary>
    public string SortBy { get; set; } = "OrderDate";

    /// <summary>
    /// Sort direction (asc/desc)
    /// </summary>
    public string SortDirection { get; set; } = "desc";

    public GetCustomerOrdersQuery(
        Guid customerId,
        int page = 1, 
        int pageSize = 20, 
        OrderStatus? status = null,
        DateTime? fromDate = null, 
        DateTime? toDate = null,
        string sortBy = "OrderDate", 
        string sortDirection = "desc")
    {
        CustomerId = customerId;
        Page = Math.Max(1, page);
        PageSize = Math.Max(1, Math.Min(50, pageSize)); // Smaller page size for customer queries
        Status = status;
        FromDate = fromDate;
        ToDate = toDate;
        SortBy = sortBy;
        SortDirection = sortDirection.ToLowerInvariant();
    }
}

/// <summary>
/// Query to get order statistics
/// </summary>
public class GetOrderStatisticsQuery : IRequest<ApiResponse<OrderStatisticsDto>>
{
    /// <summary>
    /// Start date for statistics
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// End date for statistics
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Customer ID for customer-specific statistics (optional)
    /// </summary>
    public Guid? CustomerId { get; set; }

    public GetOrderStatisticsQuery(DateTime? fromDate = null, DateTime? toDate = null, Guid? customerId = null)
    {
        FromDate = fromDate;
        ToDate = toDate;
        CustomerId = customerId;
    }
}

/// <summary>
/// DTO for order statistics
/// </summary>
public class OrderStatisticsDto
{
    /// <summary>
    /// Total number of orders
    /// </summary>
    public int TotalOrders { get; set; }

    /// <summary>
    /// Total revenue amount
    /// </summary>
    public decimal TotalRevenue { get; set; }

    /// <summary>
    /// Average order value
    /// </summary>
    public decimal AverageOrderValue { get; set; }

    /// <summary>
    /// Number of orders by status
    /// </summary>
    public Dictionary<OrderStatus, int> OrdersByStatus { get; set; } = new();

    /// <summary>
    /// Number of orders by payment status
    /// </summary>
    public Dictionary<PaymentStatus, int> OrdersByPaymentStatus { get; set; } = new();

    /// <summary>
    /// Orders created today
    /// </summary>
    public int OrdersToday { get; set; }

    /// <summary>
    /// Orders created this week
    /// </summary>
    public int OrdersThisWeek { get; set; }

    /// <summary>
    /// Orders created this month
    /// </summary>
    public int OrdersThisMonth { get; set; }
}