using MediatR;
using Microsoft.AspNetCore.Mvc;
using ECommerceHub.OrderService.Application.Commands;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Application.Queries;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.OrderService.API.Controllers;

/// <summary>
/// Controller for managing orders
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IMediator mediator, ILogger<OrdersController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new order
    /// </summary>
    /// <param name="orderData">Order creation data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created order</returns>
    /// <response code="201">Order created successfully</response>
    /// <response code="400">Invalid order data</response>
    /// <response code="409">Insufficient stock or business rule violation</response>
    /// <response code="503">External service unavailable</response>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> CreateOrder(
        [FromBody] CreateOrderDto orderData,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received request to create order for customer {CustomerId}", orderData.CustomerId);

        var correlationId = GetCorrelationId();
        var command = new CreateOrderCommand(orderData, correlationId);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.Success)
        {
            return CreatedAtAction(
                nameof(GetOrder),
                new { id = result.Data!.Id },
                result);
        }

        return BadRequest(result);
    }

    /// <summary>
    /// Gets an order by ID
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="includeItems">Whether to include order items</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order details</returns>
    /// <response code="200">Order found</response>
    /// <response code="404">Order not found</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> GetOrder(
        [FromRoute] Guid id,
        [FromQuery] bool includeItems = true,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Received request to get order {OrderId}", id);

        var query = new GetOrderByIdQuery(id, includeItems);
        var result = await _mediator.Send(query, cancellationToken);

        if (result.Success)
        {
            return Ok(result);
        }

        return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true ? NotFound(result) : BadRequest(result);
    }

    /// <summary>
    /// Gets orders with pagination and filtering
    /// </summary>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="pageSize">Page size (max 100)</param>
    /// <param name="status">Filter by order status</param>
    /// <param name="paymentStatus">Filter by payment status</param>
    /// <param name="fromDate">Filter orders from this date</param>
    /// <param name="toDate">Filter orders to this date</param>
    /// <param name="searchTerm">Search term for order number or customer name</param>
    /// <param name="sortBy">Sort field</param>
    /// <param name="sortDirection">Sort direction (asc/desc)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of orders</returns>
    /// <response code="200">Orders retrieved successfully</response>
    /// <response code="400">Invalid query parameters</response>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderSummaryDto>>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderSummaryDto>>>> GetOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] OrderStatus? status = null,
        [FromQuery] PaymentStatus? paymentStatus = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string sortBy = "OrderDate",
        [FromQuery] string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Received request to get orders - Page: {Page}, PageSize: {PageSize}", page, pageSize);

        var query = new GetOrdersQuery(
            page, pageSize, status, paymentStatus, fromDate, toDate, 
            searchTerm, sortBy, sortDirection);

        var result = await _mediator.Send(query, cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Updates order status
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="statusData">Status update data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated order</returns>
    /// <response code="200">Order status updated successfully</response>
    /// <response code="400">Invalid status update data</response>
    /// <response code="404">Order not found</response>
    [HttpPut("{id}/status")]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> UpdateOrderStatus(
        [FromRoute] Guid id,
        [FromBody] UpdateOrderStatusDto statusData,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received request to update order {OrderId} status to {Status}", id, statusData.Status);

        var correlationId = GetCorrelationId();
        var command = new UpdateOrderStatusCommand(id, statusData, correlationId);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.Success)
        {
            return Ok(result);
        }

        return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true ? NotFound(result) : BadRequest(result);
    }

    /// <summary>
    /// Cancels an order
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="cancellationData">Cancellation data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cancelled order</returns>
    /// <response code="200">Order cancelled successfully</response>
    /// <response code="400">Invalid cancellation data or operation not allowed</response>
    /// <response code="404">Order not found</response>
    [HttpPost("{id}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> CancelOrder(
        [FromRoute] Guid id,
        [FromBody] CancelOrderDto cancellationData,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received request to cancel order {OrderId}", id);

        var correlationId = GetCorrelationId();
        var command = new CancelOrderCommand(id, cancellationData, correlationId);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.Success)
        {
            return Ok(result);
        }

        return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true ? NotFound(result) : BadRequest(result);
    }

    /// <summary>
    /// Gets orders for a specific customer
    /// </summary>
    /// <param name="customerId">Customer ID</param>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="pageSize">Page size (max 50)</param>
    /// <param name="status">Filter by order status</param>
    /// <param name="fromDate">Filter orders from this date</param>
    /// <param name="toDate">Filter orders to this date</param>
    /// <param name="sortBy">Sort field</param>
    /// <param name="sortDirection">Sort direction (asc/desc)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of customer orders</returns>
    /// <response code="200">Customer orders retrieved successfully</response>
    /// <response code="400">Invalid query parameters</response>
    [HttpGet("customer/{customerId}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderSummaryDto>>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderSummaryDto>>>> GetCustomerOrders(
        [FromRoute] Guid customerId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] OrderStatus? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string sortBy = "OrderDate",
        [FromQuery] string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Received request to get orders for customer {CustomerId} - Page: {Page}, PageSize: {PageSize}", 
            customerId, page, pageSize);

        var query = new GetCustomerOrdersQuery(
            customerId, page, pageSize, status, fromDate, toDate, sortBy, sortDirection);

        var result = await _mediator.Send(query, cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Gets order statistics
    /// </summary>
    /// <param name="fromDate">Start date for statistics</param>
    /// <param name="toDate">End date for statistics</param>
    /// <param name="customerId">Customer ID for customer-specific statistics (optional)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order statistics</returns>
    /// <response code="200">Statistics retrieved successfully</response>
    [HttpGet("statistics")]
    [ProducesResponseType(typeof(ApiResponse<OrderStatisticsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OrderStatisticsDto>>> GetOrderStatistics(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? customerId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Received request to get order statistics");

        var query = new GetOrderStatisticsQuery(fromDate, toDate, customerId);
        var result = await _mediator.Send(query, cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Updates payment information for an order
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="paymentData">Payment update data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated order</returns>
    /// <response code="200">Payment updated successfully</response>
    /// <response code="400">Invalid payment data</response>
    /// <response code="404">Order not found</response>
    [HttpPut("{id}/payment")]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> UpdateOrderPayment(
        [FromRoute] Guid id,
        [FromBody] UpdatePaymentDto paymentData,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received request to update payment for order {OrderId}", id);

        var correlationId = GetCorrelationId();
        var command = new UpdateOrderPaymentCommand(id, paymentData, correlationId);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.Success)
        {
            return Ok(result);
        }

        return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true ? NotFound(result) : BadRequest(result);
    }

    private string GetCorrelationId()
    {
        return HttpContext.Request.Headers["X-Correlation-ID"].FirstOrDefault() 
               ?? Guid.NewGuid().ToString();
    }
}