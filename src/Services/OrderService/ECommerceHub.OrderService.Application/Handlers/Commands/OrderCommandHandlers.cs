using AutoMapper;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using ECommerceHub.OrderService.Application.Commands;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Application.Exceptions;
using ECommerceHub.OrderService.Application.Services;
using ECommerceHub.OrderService.Infrastructure.Persistence;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.OrderService.Application.Handlers.Commands;

/// <summary>
/// Handler for CreateOrderCommand
/// </summary>
public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, ApiResponse<OrderDto>>
{
    private readonly IOrderService _orderService;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateOrderDto> _validator;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IOrderService orderService,
        IMapper mapper,
        IValidator<CreateOrderDto> validator,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _orderService = orderService;
        _mapper = mapper;
        _validator = validator;
        _logger = logger;
    }

    public async Task<ApiResponse<OrderDto>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing CreateOrderCommand for customer {CustomerId}", request.OrderData.CustomerId);

        try
        {
            // Validate the request
            var validationResult = await _validator.ValidateAsync(request.OrderData, cancellationToken);
            if (!validationResult.IsValid)
            {
                var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToArray();
                return ApiResponse<OrderDto>.FailureResult("Validation failed", errors);
            }

            // Create the order
            var order = await _orderService.CreateOrderAsync(request.OrderData, request.CorrelationId, cancellationToken);

            // Map to DTO
            var orderDto = _mapper.Map<OrderDto>(order);

            _logger.LogInformation("Order {OrderId} created successfully", order.Id);

            return ApiResponse<OrderDto>.SuccessResult(orderDto, "Order created successfully");
        }
        catch (OrderValidationException ex)
        {
            _logger.LogWarning(ex, "Order validation failed for customer {CustomerId}", request.OrderData.CustomerId);
            return ApiResponse<OrderDto>.FailureResult("Order validation failed", new[] { ex.Message });
        }
        catch (InsufficientStockException ex)
        {
            _logger.LogWarning(ex, "Insufficient stock for order creation");
            return ApiResponse<OrderDto>.FailureResult("Insufficient stock", new[] { ex.Message });
        }
        catch (CustomerValidationException ex)
        {
            _logger.LogWarning(ex, "Customer validation failed");
            return ApiResponse<OrderDto>.FailureResult("Customer validation failed", new[] { ex.Message });
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogError(ex, "External service error during order creation");
            return ApiResponse<OrderDto>.FailureResult("Service temporarily unavailable", new[] { "Please try again later" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during order creation");
            return ApiResponse<OrderDto>.FailureResult("An unexpected error occurred", new[] { "Please contact support" });
        }
    }
}

/// <summary>
/// Handler for CancelOrderCommand
/// </summary>
public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, ApiResponse<OrderDto>>
{
    private readonly IOrderService _orderService;
    private readonly IMapper _mapper;
    private readonly IValidator<CancelOrderDto> _validator;
    private readonly ILogger<CancelOrderCommandHandler> _logger;

    public CancelOrderCommandHandler(
        IOrderService orderService,
        IMapper mapper,
        IValidator<CancelOrderDto> validator,
        ILogger<CancelOrderCommandHandler> logger)
    {
        _orderService = orderService;
        _mapper = mapper;
        _validator = validator;
        _logger = logger;
    }

    public async Task<ApiResponse<OrderDto>> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing CancelOrderCommand for order {OrderId}", request.OrderId);

        try
        {
            // Validate the request
            var validationResult = await _validator.ValidateAsync(request.CancellationData, cancellationToken);
            if (!validationResult.IsValid)
            {
                var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToArray();
                return ApiResponse<OrderDto>.FailureResult("Validation failed", errors);
            }

            // Cancel the order
            var order = await _orderService.CancelOrderAsync(request.OrderId, request.CancellationData, request.CorrelationId, cancellationToken);

            // Map to DTO
            var orderDto = _mapper.Map<OrderDto>(order);

            _logger.LogInformation("Order {OrderId} cancelled successfully", request.OrderId);

            return ApiResponse<OrderDto>.SuccessResult(orderDto, "Order cancelled successfully");
        }
        catch (OrderNotFoundException ex)
        {
            _logger.LogWarning(ex, "Order {OrderId} not found for cancellation", request.OrderId);
            return ApiResponse<OrderDto>.FailureResult("Order not found");
        }
        catch (InvalidOrderOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid cancellation operation for order {OrderId}", request.OrderId);
            return ApiResponse<OrderDto>.FailureResult("Invalid operation", new[] { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during order cancellation");
            return ApiResponse<OrderDto>.FailureResult("An unexpected error occurred", new[] { "Please contact support" });
        }
    }
}

/// <summary>
/// Handler for UpdateOrderStatusCommand
/// </summary>
public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, ApiResponse<OrderDto>>
{
    private readonly IOrderService _orderService;
    private readonly IMapper _mapper;
    private readonly IValidator<UpdateOrderStatusDto> _validator;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;

    public UpdateOrderStatusCommandHandler(
        IOrderService orderService,
        IMapper mapper,
        IValidator<UpdateOrderStatusDto> validator,
        ILogger<UpdateOrderStatusCommandHandler> logger)
    {
        _orderService = orderService;
        _mapper = mapper;
        _validator = validator;
        _logger = logger;
    }

    public async Task<ApiResponse<OrderDto>> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing UpdateOrderStatusCommand for order {OrderId} to status {Status}", 
            request.OrderId, request.StatusData.Status);

        try
        {
            // Validate the request
            var validationResult = await _validator.ValidateAsync(request.StatusData, cancellationToken);
            if (!validationResult.IsValid)
            {
                var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToArray();
                return ApiResponse<OrderDto>.FailureResult("Validation failed", errors);
            }

            // Update the order status
            var order = await _orderService.UpdateOrderStatusAsync(request.OrderId, request.StatusData, request.CorrelationId, cancellationToken);

            // Map to DTO
            var orderDto = _mapper.Map<OrderDto>(order);

            _logger.LogInformation("Order {OrderId} status updated successfully to {Status}", request.OrderId, request.StatusData.Status);

            return ApiResponse<OrderDto>.SuccessResult(orderDto, "Order status updated successfully");
        }
        catch (OrderNotFoundException ex)
        {
            _logger.LogWarning(ex, "Order {OrderId} not found for status update", request.OrderId);
            return ApiResponse<OrderDto>.FailureResult("Order not found");
        }
        catch (InvalidOrderOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid status update operation for order {OrderId}", request.OrderId);
            return ApiResponse<OrderDto>.FailureResult("Invalid operation", new[] { ex.Message });
        }
        catch (OrderValidationException ex)
        {
            _logger.LogWarning(ex, "Validation failed for order status update");
            return ApiResponse<OrderDto>.FailureResult("Validation failed", new[] { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during order status update");
            return ApiResponse<OrderDto>.FailureResult("An unexpected error occurred", new[] { "Please contact support" });
        }
    }
}

/// <summary>
/// Handler for UpdateOrderPaymentCommand
/// </summary>
public class UpdateOrderPaymentCommandHandler : IRequestHandler<UpdateOrderPaymentCommand, ApiResponse<OrderDto>>
{
    private readonly IOrderService _orderService;
    private readonly IMapper _mapper;
    private readonly IValidator<UpdatePaymentDto> _validator;
    private readonly ILogger<UpdateOrderPaymentCommandHandler> _logger;

    public UpdateOrderPaymentCommandHandler(
        IOrderService orderService,
        IMapper mapper,
        IValidator<UpdatePaymentDto> validator,
        ILogger<UpdateOrderPaymentCommandHandler> logger)
    {
        _orderService = orderService;
        _mapper = mapper;
        _validator = validator;
        _logger = logger;
    }

    public async Task<ApiResponse<OrderDto>> Handle(UpdateOrderPaymentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing UpdateOrderPaymentCommand for order {OrderId}", request.OrderId);

        try
        {
            // Validate the request
            var validationResult = await _validator.ValidateAsync(request.PaymentData, cancellationToken);
            if (!validationResult.IsValid)
            {
                var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToArray();
                return ApiResponse<OrderDto>.FailureResult("Validation failed", errors);
            }

            // Update the order payment
            var order = await _orderService.UpdateOrderPaymentAsync(request.OrderId, request.PaymentData, request.CorrelationId, cancellationToken);

            // Map to DTO
            var orderDto = _mapper.Map<OrderDto>(order);

            _logger.LogInformation("Order {OrderId} payment updated successfully", request.OrderId);

            return ApiResponse<OrderDto>.SuccessResult(orderDto, "Order payment updated successfully");
        }
        catch (OrderNotFoundException ex)
        {
            _logger.LogWarning(ex, "Order {OrderId} not found for payment update", request.OrderId);
            return ApiResponse<OrderDto>.FailureResult("Order not found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during order payment update");
            return ApiResponse<OrderDto>.FailureResult("An unexpected error occurred", new[] { "Please contact support" });
        }
    }
}