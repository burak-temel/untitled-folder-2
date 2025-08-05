using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Application.Exceptions;
using ECommerceHub.OrderService.Application.Queries;
using ECommerceHub.OrderService.Infrastructure.Persistence;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.OrderService.Application.Handlers.Queries;

/// <summary>
/// Handler for GetOrderByIdQuery
/// </summary>
public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, ApiResponse<OrderDto>>
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<GetOrderByIdQueryHandler> _logger;

    public GetOrderByIdQueryHandler(
        IOrderUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<GetOrderByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApiResponse<OrderDto>> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Processing GetOrderByIdQuery for order {OrderId}", request.OrderId);

        try
        {
            var order = request.IncludeItems 
                ? await _unitOfWork.Orders.GetByIdWithItemsAsync(request.OrderId)
                : await _unitOfWork.Orders.GetByIdAsync(request.OrderId);

            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found", request.OrderId);
                return ApiResponse<OrderDto>.FailureResult("Order not found");
            }

            var orderDto = _mapper.Map<OrderDto>(order);

            _logger.LogDebug("Order {OrderId} retrieved successfully", request.OrderId);

            return ApiResponse<OrderDto>.SuccessResult(orderDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", request.OrderId);
            return ApiResponse<OrderDto>.FailureResult("An error occurred while retrieving the order");
        }
    }
}

/// <summary>
/// Handler for GetOrdersQuery
/// </summary>
public class GetOrdersQueryHandler : IRequestHandler<GetOrdersQuery, ApiResponse<PagedResult<OrderSummaryDto>>>
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<GetOrdersQueryHandler> _logger;

    public GetOrdersQueryHandler(
        IOrderUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<GetOrdersQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApiResponse<PagedResult<OrderSummaryDto>>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Processing GetOrdersQuery - Page: {Page}, PageSize: {PageSize}", request.Page, request.PageSize);

        try
        {
            var (orders, totalCount) = await _unitOfWork.Orders.GetOrdersPagedAsync(
                page: request.Page,
                pageSize: request.PageSize,
                status: request.Status,
                paymentStatus: request.PaymentStatus,
                fromDate: request.FromDate,
                toDate: request.ToDate,
                searchTerm: request.SearchTerm,
                sortBy: request.SortBy,
                sortDirection: request.SortDirection);

            var orderDtos = _mapper.Map<List<OrderSummaryDto>>(orders);

            var pagedResult = new PagedResult<OrderSummaryDto>
            {
                Items = orderDtos,
                TotalCount = totalCount,
                PageNumber = request.Page,
                PageSize = request.PageSize,
                // TotalPages is calculated automatically
            };

            _logger.LogDebug("Retrieved {Count} orders out of {Total} total", orderDtos.Count, totalCount);

            return ApiResponse<PagedResult<OrderSummaryDto>>.SuccessResult(pagedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders");
            return ApiResponse<PagedResult<OrderSummaryDto>>.FailureResult("An error occurred while retrieving orders");
        }
    }
}

/// <summary>
/// Handler for GetCustomerOrdersQuery
/// </summary>
public class GetCustomerOrdersQueryHandler : IRequestHandler<GetCustomerOrdersQuery, ApiResponse<PagedResult<OrderSummaryDto>>>
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<GetCustomerOrdersQueryHandler> _logger;

    public GetCustomerOrdersQueryHandler(
        IOrderUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<GetCustomerOrdersQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApiResponse<PagedResult<OrderSummaryDto>>> Handle(GetCustomerOrdersQuery request, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Processing GetCustomerOrdersQuery for customer {CustomerId} - Page: {Page}, PageSize: {PageSize}", 
            request.CustomerId, request.Page, request.PageSize);

        try
        {
            var (orders, totalCount) = await _unitOfWork.Orders.GetCustomerOrdersPagedAsync(
                customerId: request.CustomerId,
                page: request.Page,
                pageSize: request.PageSize,
                status: request.Status,
                fromDate: request.FromDate,
                toDate: request.ToDate,
                sortBy: request.SortBy,
                sortDirection: request.SortDirection);

            var orderDtos = _mapper.Map<List<OrderSummaryDto>>(orders);

            var pagedResult = new PagedResult<OrderSummaryDto>
            {
                Items = orderDtos,
                TotalCount = totalCount,
                PageNumber = request.Page,
                PageSize = request.PageSize,
                // TotalPages is calculated automatically
            };

            _logger.LogDebug("Retrieved {Count} orders for customer {CustomerId} out of {Total} total", 
                orderDtos.Count, request.CustomerId, totalCount);

            return ApiResponse<PagedResult<OrderSummaryDto>>.SuccessResult(pagedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders for customer {CustomerId}", request.CustomerId);
            return ApiResponse<PagedResult<OrderSummaryDto>>.FailureResult("An error occurred while retrieving customer orders");
        }
    }
}

/// <summary>
/// Handler for GetOrderStatisticsQuery
/// </summary>
public class GetOrderStatisticsQueryHandler : IRequestHandler<GetOrderStatisticsQuery, ApiResponse<OrderStatisticsDto>>
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly ILogger<GetOrderStatisticsQueryHandler> _logger;
    private readonly IMapper _mapper;

    public GetOrderStatisticsQueryHandler(
        IOrderUnitOfWork unitOfWork,
        ILogger<GetOrderStatisticsQueryHandler> logger,
        IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _mapper = mapper;
    }

    public async Task<ApiResponse<OrderStatisticsDto>> Handle(GetOrderStatisticsQuery request, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Processing GetOrderStatisticsQuery");

        try
        {
            var statistics = await _unitOfWork.Orders.GetOrderStatisticsAsync(
                fromDate: request.FromDate,
                toDate: request.ToDate,
                customerId: request.CustomerId);

            _logger.LogDebug("Order statistics retrieved successfully");

            var dto = _mapper.Map<OrderStatisticsDto>(statistics);
            return ApiResponse<OrderStatisticsDto>.SuccessResult(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order statistics");
            return ApiResponse<OrderStatisticsDto>.FailureResult("An error occurred while retrieving order statistics");
        }
    }
}