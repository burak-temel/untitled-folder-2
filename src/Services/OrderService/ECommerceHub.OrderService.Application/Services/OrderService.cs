using AutoMapper;
using Microsoft.Extensions.Logging;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Application.Exceptions;
using AppOrderItemDto = ECommerceHub.OrderService.Application.DTOs.OrderItemDto;
using EventOrderItemDto = ECommerceHub.Shared.Domain.Events.Orders.OrderItemDto;
using AppAddressDto = ECommerceHub.OrderService.Application.DTOs.AddressDto;
using EventAddressDto = ECommerceHub.Shared.Domain.Events.Orders.AddressDto;
using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.OrderService.Domain.Events;
using ECommerceHub.OrderService.Domain.ValueObjects;
using ECommerceHub.OrderService.Infrastructure.Persistence;
using ECommerceHub.Shared.Domain.ValueObjects;
using ECommerceHub.Shared.Infrastructure.Messaging;
using SharedOrderCreatedEvent = ECommerceHub.Shared.Domain.Events.Orders.OrderCreatedEvent;

namespace ECommerceHub.OrderService.Application.Services;

/// <summary>
/// Implementation of order business logic service
/// </summary>
public class OrderService : IOrderService
{
    private readonly IOrderUnitOfWork _unitOfWork;
    private readonly IMessageBus _messageBus;
    private readonly IOrderMonitoringService _monitoringService;
    private readonly IOrderMetricsService _metricsService;
    private readonly IMapper _mapper;
    private readonly ILogger<OrderService> _logger;

    private const decimal MinimumOrderAmount = 5.00m;
    private const decimal MaximumOrderAmount = 10000.00m;
    private const int StockReservationTimeoutSeconds = 30;
    private const int PaymentProcessingTimeoutSeconds = 60;

    public OrderService(
        IOrderUnitOfWork unitOfWork,
        IMessageBus messageBus,
        IOrderMonitoringService monitoringService,
        IOrderMetricsService metricsService,
        IMapper mapper,
        ILogger<OrderService> logger)
    {
        _unitOfWork = unitOfWork;
        _messageBus = messageBus;
        _monitoringService = monitoringService;
        _metricsService = metricsService;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Order> CreateOrderAsync(CreateOrderDto orderData, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        _logger.LogInformation("Creating order for customer {CustomerId}", orderData.CustomerId);

        // Validate business rules
        var validationResult = await ValidateBusinessRulesAsync(orderData, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new OrderValidationException(string.Join("; ", validationResult.Errors));
        }

        // Validate customer
        var orderTotal = orderData.OrderItems.Sum(x => x.UnitPrice * x.Quantity);
        var isCustomerValid = await ValidateCustomerAsync(orderData.CustomerId, orderTotal, cancellationToken);
        if (!isCustomerValid)
        {
            throw new CustomerValidationException(orderData.CustomerId, "Customer validation failed");
        }

        // Check stock availability using event-driven approach
        var stockCheckSuccess = await CheckStockAvailabilityAsync(orderData.OrderItems, correlationId, cancellationToken);

        Order order;
        try
        {
            // Calculate totals
            var totals = await CalculateOrderTotalsAsync(orderData.OrderItems, orderData.ShippingAddress, cancellationToken);

            // Create order
            var customerInfo = _mapper.Map<CustomerInfo>(orderData.CustomerInfo);
            var shippingAddress = _mapper.Map<Address>(orderData.ShippingAddress);
            var billingAddress = orderData.BillingAddress != null 
                ? _mapper.Map<Address>(orderData.BillingAddress) 
                : null;

            var orderNumber = GenerateOrderNumber();
            order = new Order(orderNumber, orderData.CustomerId, customerInfo, shippingAddress, billingAddress, orderData.Notes);

            // Add items to order
            foreach (var itemDto in orderData.OrderItems)
            {
                order.AddItem(
                    itemDto.ProductId,
                    itemDto.ProductName,
                    new Money(itemDto.UnitPrice, itemDto.Currency),
                    itemDto.Quantity,
                    itemDto.ProductSku);
            }

            // Set calculated amounts
            order.SetTaxAmount(new Money(totals.TaxAmount, totals.Currency));
            order.SetShippingAmount(new Money(totals.ShippingAmount, totals.Currency));

            // Save order
            await _unitOfWork.Orders.AddAsync(order);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Order {OrderId} created successfully", order.Id);
            
            // Record metrics
            _metricsService.RecordOrderCreated(order);
            _metricsService.RecordOrderProcessingTime("create_order", DateTime.UtcNow - startTime);

            // Publish order created event
            var orderCreatedEvent = _mapper.Map<SharedOrderCreatedEvent>(order);
            
            await _messageBus.PublishAsync(
                orderCreatedEvent,
                "ecommerce.events",
                "order.created",
                new MessageProperties { CorrelationId = correlationId ?? Guid.NewGuid().ToString() },
                cancellationToken);

            // Publish monitoring event
            await _monitoringService.PublishOrderCreatedAsync(order, correlationId, cancellationToken);

            // Process payment if payment method is provided
            if (!string.IsNullOrEmpty(orderData.PaymentMethod))
            {
                try
                {
                    var paymentResult = await ProcessPaymentAsync(order, orderData.PaymentMethod, correlationId, cancellationToken);
                    if (paymentResult.IsSuccessful)
                    {
                        order.UpdatePayment(PaymentStatus.Paid, orderData.PaymentMethod, paymentResult.TransactionId);
                        order.Confirm();
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
                        
                        // Publish order confirmed event
                        var orderConfirmedEvent = new OrderConfirmedEvent(order.Id, order.OrderNumber, order.CustomerId, order.OrderItems.ToList());
                        await _messageBus.PublishAsync(
                            orderConfirmedEvent,
                            "ecommerce.events",
                            "order.confirmed",
                            new MessageProperties { CorrelationId = correlationId ?? Guid.NewGuid().ToString() },
                            cancellationToken);
                        
                        // Record payment success
                        _metricsService.RecordPaymentProcessed(order, true, orderData.PaymentMethod);
                    }
                    else
                    {
                        _metricsService.RecordPaymentProcessed(order, false, orderData.PaymentMethod);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Payment processing failed for order {OrderId}, order will remain pending", order.Id);
                    _metricsService.RecordPaymentProcessed(order, false, orderData.PaymentMethod);
                    // Order remains in pending status for manual payment processing
                }
            }

            return order;
        }
        catch (Exception)
        {
            // Release stock on failure - commented out as request-response pattern is not implemented
            // try
            // {
            //     await ReleaseStockAsync(reservationId, [], correlationId, cancellationToken);
            // }
            // catch (Exception ex)
            // {
            //     _logger.LogError(ex, "Failed to release stock reservation {ReservationId}", reservationId);
            // }
            throw;
        }
    }

    public async Task<Order> CancelOrderAsync(Guid orderId, CancelOrderDto cancellationData, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Cancelling order {OrderId}", orderId);

        var order = await _unitOfWork.Orders.GetByIdWithItemsAsync(orderId);
        if (order == null)
        {
            throw new OrderNotFoundException(orderId);
        }

        // Validate cancellation is allowed
        if (order.Status == OrderStatus.Delivered)
        {
            throw new InvalidOrderOperationException(orderId, "Cancel", order.Status.ToString());
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOrderOperationException(orderId, "Cancel", "Already cancelled");
        }

        // Cancel the order
        var previousStatus = order.Status;
        order.Cancel(cancellationData.Reason);
        
        // Record metrics
        _metricsService.RecordOrderStatusChanged(order, previousStatus, order.Status);
        _metricsService.RecordOrderCancelled(order, cancellationData.Reason);

        // Save changes
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderId} cancelled successfully", orderId);

        // Publish order cancelled event
        var orderCancelledMessage = _mapper.Map<OrderCancelledMessage>(order);
        orderCancelledMessage.CorrelationId = correlationId ?? Guid.NewGuid().ToString();
        orderCancelledMessage.ProcessRefund = cancellationData.ProcessRefund;

        await _messageBus.PublishAsync(
            orderCancelledMessage,
            "ecommerce.events",
            "order.cancelled",
            cancellationToken: cancellationToken);

        // Publish monitoring event
        await _monitoringService.PublishOrderCancelledAsync(order, cancellationData.Reason, correlationId, cancellationToken);

        // Release stock
        var orderItems = _mapper.Map<List<AppOrderItemDto>>(order.OrderItems);
        await ReleaseStockAsync("", orderItems, correlationId, cancellationToken);

        return order;
    }

    public async Task<Order> UpdateOrderStatusAsync(Guid orderId, UpdateOrderStatusDto statusData, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating order {OrderId} status to {NewStatus}", orderId, statusData.Status);

        var order = await _unitOfWork.Orders.GetByIdWithItemsAsync(orderId);
        if (order == null)
        {
            throw new OrderNotFoundException(orderId);
        }

        var previousStatus = order.Status;

        // Record status change metrics
        _metricsService.RecordOrderStatusChanged(order, previousStatus, statusData.Status);
        
        // Update status based on new status
        switch (statusData.Status)
        {
            case OrderStatus.Confirmed:
                order.Confirm();
                break;
            case OrderStatus.Shipped:
                if (string.IsNullOrEmpty(statusData.TrackingNumber))
                {
                    throw new OrderValidationException("Tracking number is required when shipping an order");
                }
                order.Ship(statusData.TrackingNumber, statusData.ExpectedDeliveryDate);
                break;
            case OrderStatus.Delivered:
                order.MarkAsDelivered();
                break;
            case OrderStatus.Cancelled:
                var reason = statusData.Reason ?? "Cancelled by system";
                order.Cancel(reason);
                break;
            default:
                throw new InvalidOrderOperationException($"Status transition to {statusData.Status} is not supported");
        }

        // Save changes
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderId} status updated from {PreviousStatus} to {NewStatus}", orderId, previousStatus, statusData.Status);

        // Publish status changed event
        var statusChangedMessage = _mapper.Map<OrderStatusChangedMessage>(order);
        statusChangedMessage.CorrelationId = correlationId ?? Guid.NewGuid().ToString();
        statusChangedMessage.PreviousStatus = previousStatus.ToString();

        await _messageBus.PublishAsync(
            statusChangedMessage,
            "ecommerce.events",
            "order.status.changed",
            cancellationToken: cancellationToken);

        return order;
    }

    public async Task<Order> UpdateOrderPaymentAsync(Guid orderId, UpdatePaymentDto paymentData, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating payment for order {OrderId}", orderId);

        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new OrderNotFoundException(orderId);
        }

        order.UpdatePayment(paymentData.PaymentStatus, paymentData.PaymentMethod, paymentData.TransactionId);

        // If payment is successful and order is still pending, confirm it
        if (paymentData.PaymentStatus == PaymentStatus.Paid && order.Status == OrderStatus.Pending)
        {
            order.Confirm();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment updated for order {OrderId}", orderId);

        return order;
    }

    public async Task<bool> ValidateCustomerAsync(Guid customerId, decimal orderAmount, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Validating customer {CustomerId} for order amount {OrderAmount}", customerId, orderAmount);

        // In a real implementation, this would check:
        // - Customer exists
        // - Customer is active
        // - Customer has sufficient credit limit
        // - Customer doesn't have payment issues
        
        // For demo purposes, always return true
        // You would integrate with Customer Service here
        await Task.Delay(10, cancellationToken); // Simulate async call
        return true;
    }

    public async Task<string> ReserveStockAsync(List<CreateOrderItemDto> orderItems, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Reserving stock for {ItemCount} items", orderItems.Count);

        var reservationId = Guid.NewGuid().ToString();
        var reservationItems = orderItems.Select(item => new StockReservationItem
        {
            ProductId = item.ProductId,
            Quantity = item.Quantity
        }).ToList();

        var reserveStockRequest = new ReserveStockRequest
        {
            CorrelationId = correlationId ?? Guid.NewGuid().ToString(),
            OrderId = Guid.NewGuid(), // This would be set properly in real implementation
            OrderNumber = "TEMP", // This would be set properly in real implementation
            Items = reservationItems,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };

        try
        {
            // Use request-response pattern to reserve stock
            var response = await _messageBus.RequestAsync<ReserveStockRequest, StockReservedMessage>(
                reserveStockRequest,
                "stock",
                "stock.reserve",
                TimeSpan.FromSeconds(StockReservationTimeoutSeconds),
                cancellationToken);

            _logger.LogInformation("Stock reserved successfully with reservation ID {ReservationId}", response.ReservationId);
            _metricsService.RecordStockReservation(true, orderItems.Count);
            return response.ReservationId;
        }
        catch (TimeoutException)
        {
            _logger.LogError("Stock reservation timed out for correlation ID {CorrelationId}", correlationId);
            _metricsService.RecordStockReservation(false, orderItems.Count);
            throw new ExternalServiceException("StockService", "Stock reservation request timed out");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stock reservation failed for correlation ID {CorrelationId}", correlationId);
            _metricsService.RecordStockReservation(false, orderItems.Count);
            throw new ExternalServiceException("StockService", "Stock reservation failed", ex);
        }
    }

    public async Task<bool> ReleaseStockAsync(string reservationId, List<AppOrderItemDto> orderItems, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Releasing stock reservation {ReservationId}", reservationId);

        var releaseItems = orderItems.Select(item => new StockReservationItem
        {
            ProductId = item.ProductId,
            Quantity = item.Quantity
        }).ToList();

        var releaseStockRequest = new ReleaseStockRequest
        {
            CorrelationId = correlationId ?? Guid.NewGuid().ToString(),
            ReservationId = reservationId,
            Items = releaseItems
        };

        try
        {
            await _messageBus.PublishAsync(
                releaseStockRequest,
                "stock",
                "stock.release",
                cancellationToken: cancellationToken);

            _logger.LogInformation("Stock release request sent for reservation ID {ReservationId}", reservationId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to release stock reservation {ReservationId}", reservationId);
            return false;
        }
    }

    public async Task<PaymentResult> ProcessPaymentAsync(Order order, string paymentMethod, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Processing payment for order {OrderId} using method {PaymentMethod}", order.Id, paymentMethod);

        var paymentRequest = new ProcessPaymentRequest
        {
            CorrelationId = correlationId ?? Guid.NewGuid().ToString(),
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Amount = order.TotalAmount.Amount,
            Currency = order.TotalAmount.Currency,
            CustomerId = order.CustomerId,
            PaymentMethod = paymentMethod,
            Metadata = new Dictionary<string, string>
            {
                ["OrderNumber"] = order.OrderNumber,
                ["CustomerEmail"] = order.CustomerInfo.Email
            }
        };

        try
        {
            var response = await _messageBus.RequestAsync<ProcessPaymentRequest, PaymentProcessedMessage>(
                paymentRequest,
                "payments",
                "payment.process",
                TimeSpan.FromSeconds(PaymentProcessingTimeoutSeconds),
                cancellationToken);

            _logger.LogInformation("Payment processed successfully for order {OrderId}, transaction ID {TransactionId}", 
                order.Id, response.TransactionId);

            return new PaymentResult
            {
                IsSuccessful = true,
                TransactionId = response.TransactionId,
                ProcessedAt = response.ProcessedAt
            };
        }
        catch (TimeoutException)
        {
            _logger.LogError("Payment processing timed out for order {OrderId}", order.Id);
            throw new PaymentProcessingException(order.Id, "Payment processing timed out");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Payment processing failed for order {OrderId}", order.Id);
            throw new PaymentProcessingException(order.Id, ex.Message);
        }
    }

    public async Task<OrderTotals> CalculateOrderTotalsAsync(List<CreateOrderItemDto> orderItems, AppAddressDto shippingAddress, CancellationToken cancellationToken = default)
    {
        await Task.Delay(1, cancellationToken); // Simulate async operation

        var subTotal = orderItems.Sum(item => item.UnitPrice * item.Quantity);
        
        // Simple tax calculation - in reality this would be more complex
        var taxRate = GetTaxRate(shippingAddress);
        var taxAmount = subTotal * taxRate;
        
        // Simple shipping calculation
        var shippingAmount = CalculateShippingCost(orderItems, shippingAddress);
        
        var totalAmount = subTotal + taxAmount + shippingAmount;

        return new OrderTotals
        {
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            ShippingAmount = shippingAmount,
            DiscountAmount = 0m, // No discounts in this implementation
            TotalAmount = totalAmount,
            Currency = orderItems.FirstOrDefault()?.Currency ?? "USD"
        };
    }

    public async Task<BusinessRuleValidationResult> ValidateBusinessRulesAsync(CreateOrderDto orderData, CancellationToken cancellationToken = default)
    {
        await Task.Delay(1, cancellationToken); // Simulate async operation

        var errors = new List<string>();
        var warnings = new List<string>();

        // Validate minimum order amount
        var orderTotal = orderData.OrderItems.Sum(x => x.UnitPrice * x.Quantity);
        if (orderTotal < MinimumOrderAmount)
        {
            errors.Add($"Order total {orderTotal:C} is below minimum amount {MinimumOrderAmount:C}");
        }

        // Validate maximum order amount
        if (orderTotal > MaximumOrderAmount)
        {
            errors.Add($"Order total {orderTotal:C} exceeds maximum amount {MaximumOrderAmount:C}");
        }

        // Validate maximum items per order
        if (orderData.OrderItems.Count > 50)
        {
            errors.Add("Cannot exceed 50 items per order");
        }

        // Validate item quantities
        foreach (var item in orderData.OrderItems)
        {
            if (item.Quantity > 100)
            {
                warnings.Add($"High quantity ({item.Quantity}) for product {item.ProductName}");
            }
        }

        return new BusinessRuleValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors,
            Warnings = warnings
        };
    }

    private static string GenerateOrderNumber()
    {
        return $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";
    }

    private static decimal GetTaxRate(AppAddressDto address)
    {
        // Simple tax rate based on state/country
        // In reality, this would integrate with a tax calculation service
        return address.Country.ToUpperInvariant() switch
        {
            "US" => address.State.ToUpperInvariant() switch
            {
                "CA" => 0.0875m,  // California
                "NY" => 0.08m,     // New York
                "TX" => 0.0625m,   // Texas
                _ => 0.05m         // Default US rate
            },
            "CA" => 0.13m,         // Canada
            "GB" => 0.20m,         // UK VAT
            _ => 0.0m              // No tax for other countries
        };
    }

    private static decimal CalculateShippingCost(List<CreateOrderItemDto> orderItems, AppAddressDto shippingAddress)
    {
        // Simple shipping calculation
        var totalItems = orderItems.Sum(x => x.Quantity);
        var baseShipping = 5.99m;
        var perItemShipping = 1.99m;

        var shippingCost = baseShipping + (totalItems - 1) * perItemShipping;

        // Free shipping for orders over $50
        var orderTotal = orderItems.Sum(x => x.UnitPrice * x.Quantity);
        if (orderTotal >= 50m)
        {
            shippingCost = 0m;
        }

        return shippingCost;
    }

    /// <summary>
    /// Checks stock availability using event-driven approach
    /// This method publishes a stock check request and returns immediately
    /// The stock service will respond with availability confirmation or failure
    /// </summary>
    public async Task<bool> CheckStockAvailabilityAsync(List<CreateOrderItemDto> orderItems, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Checking stock availability for {ItemCount} items", orderItems.Count);

        // Create a temporary order ID for tracking
        var tempOrderId = Guid.NewGuid();
        
        var stockCheckItems = orderItems.Select(item => new StockCheckItem
        {
            ProductId = item.ProductId,
            ProductSku = item.ProductSku,
            RequestedQuantity = item.Quantity
        }).ToList();

        var checkStockMessage = new CheckStockAvailabilityMessage
        {
            CorrelationId = correlationId ?? Guid.NewGuid().ToString(),
            OrderId = tempOrderId,
            OrderNumber = "TEMP", // Will be updated when actual order is created
            Items = stockCheckItems,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            Timestamp = DateTime.UtcNow
        };

        try
        {
            // Publish stock check request
            await _messageBus.PublishAsync(
                checkStockMessage,
                "stock.events",
                "stock.check",
                new MessageProperties
                {
                    CorrelationId = checkStockMessage.CorrelationId,
                    Headers = new Dictionary<string, object>
                    {
                        ["x-event-type"] = "StockAvailabilityCheckRequested",
                        ["x-order-id"] = tempOrderId.ToString(),
                        ["x-published-by"] = "OrderService",
                        ["x-published-at"] = DateTime.UtcNow.ToString("O")
                    }
                },
                cancellationToken);

            _logger.LogInformation("Stock availability check request sent for {ItemCount} items with correlation ID {CorrelationId}", 
                orderItems.Count, checkStockMessage.CorrelationId);

            // In event-driven approach, we return true immediately
            // The actual stock check will be handled asynchronously by the StockService
            // and the response will be processed by our event handlers
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send stock availability check request for correlation ID {CorrelationId}", correlationId);
            _metricsService.RecordStockCheckCompleted(null, false);
            throw new ExternalServiceException("StockService", "Failed to send stock availability check request", ex);
        }
    }
}