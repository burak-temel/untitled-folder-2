using ECommerceHub.Shared.Common.Exceptions;

namespace ECommerceHub.OrderService.Application.Exceptions;

/// <summary>
/// Exception thrown when an order is not found
/// </summary>
public class OrderNotFoundException : DomainException
{
    public OrderNotFoundException(Guid orderId) 
        : base("ORDER_NOT_FOUND", $"Order with ID '{orderId}' was not found")
    {
        OrderId = orderId;
    }

    public OrderNotFoundException(string orderNumber) 
        : base("ORDER_NOT_FOUND", $"Order with number '{orderNumber}' was not found")
    {
        OrderNumber = orderNumber;
    }

    public Guid? OrderId { get; }
    public string? OrderNumber { get; }
}

/// <summary>
/// Exception thrown when trying to perform an invalid operation on an order
/// </summary>
public class InvalidOrderOperationException : DomainException
{
    public InvalidOrderOperationException(string message) : base("INVALID_ORDER_OPERATION", message)
    {
    }

    public InvalidOrderOperationException(Guid orderId, string operation, string currentStatus) 
        : base("INVALID_ORDER_OPERATION", $"Cannot perform operation '{operation}' on order '{orderId}' in status '{currentStatus}'")
    {
        OrderId = orderId;
        Operation = operation;
        CurrentStatus = currentStatus;
    }

    public Guid? OrderId { get; }
    public string? Operation { get; }
    public string? CurrentStatus { get; }
}

/// <summary>
/// Exception thrown when order validation fails
/// </summary>
public class OrderValidationException : ValidationException
{
    public OrderValidationException(string message) : base("order", message)
    {
    }

    public OrderValidationException(Dictionary<string, string[]> errors) : base(errors)
    {
    }
}

/// <summary>
/// Exception thrown when stock is not available for order items
/// </summary>
public class InsufficientStockException : DomainException
{
    public InsufficientStockException(string message) : base("INSUFFICIENT_STOCK", message)
    {
    }

    public InsufficientStockException(Guid productId, int requestedQuantity, int availableQuantity)
        : base("INSUFFICIENT_STOCK", $"Insufficient stock for product '{productId}'. Requested: {requestedQuantity}, Available: {availableQuantity}")
    {
        ProductId = productId;
        RequestedQuantity = requestedQuantity;
        AvailableQuantity = availableQuantity;
    }

    public InsufficientStockException(List<StockShortage> shortages)
        : base("INSUFFICIENT_STOCK", $"Insufficient stock for {shortages.Count} product(s)")
    {
        Shortages = shortages;
    }

    public Guid? ProductId { get; }
    public int? RequestedQuantity { get; }
    public int? AvailableQuantity { get; }
    public List<StockShortage>? Shortages { get; }
}

/// <summary>
/// Represents a stock shortage for a specific product
/// </summary>
public class StockShortage
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int RequestedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public int ShortageQuantity => RequestedQuantity - AvailableQuantity;
}

/// <summary>
/// Exception thrown when customer validation fails
/// </summary>
public class CustomerValidationException : DomainException
{
    public CustomerValidationException(string message) : base("CUSTOMER_VALIDATION_ERROR", message)
    {
    }

    public CustomerValidationException(Guid customerId, string reason)
        : base("CUSTOMER_VALIDATION_ERROR", $"Customer validation failed for customer '{customerId}': {reason}")
    {
        CustomerId = customerId;
        Reason = reason;
    }

    public Guid? CustomerId { get; }
    public string? Reason { get; }
}

/// <summary>
/// Exception thrown when payment processing fails
/// </summary>
public class PaymentProcessingException : DomainException
{
    public PaymentProcessingException(string message) : base("PAYMENT_PROCESSING_ERROR", message)
    {
    }

    public PaymentProcessingException(Guid orderId, string reason)
        : base("PAYMENT_PROCESSING_ERROR", $"Payment processing failed for order '{orderId}': {reason}")
    {
        OrderId = orderId;
        Reason = reason;
    }

    public Guid? OrderId { get; }
    public string? Reason { get; }
}

/// <summary>
/// Exception thrown when external service communication fails
/// </summary>
public class ExternalServiceException : DomainException
{
    public ExternalServiceException(string serviceName, string message) 
        : base("EXTERNAL_SERVICE_ERROR", $"External service '{serviceName}' error: {message}")
    {
        ServiceName = serviceName;
    }

    public ExternalServiceException(string serviceName, string message, Exception? innerException) 
        : base("EXTERNAL_SERVICE_ERROR", $"External service '{serviceName}' error: {message}", innerException)
    {
        ServiceName = serviceName;
    }

    public string ServiceName { get; }
}

/// <summary>
/// Exception thrown when order business rules are violated
/// </summary>
public class OrderBusinessRuleException : DomainException
{
    public OrderBusinessRuleException(string ruleName, string message) 
        : base("BUSINESS_RULE_VIOLATION", $"Business rule '{ruleName}' violated: {message}")
    {
        RuleName = ruleName;
    }

    public string RuleName { get; }
}

/// <summary>
/// Exception thrown when order amount validation fails
/// </summary>
public class InvalidOrderAmountException : OrderBusinessRuleException
{
    public InvalidOrderAmountException(decimal amount, decimal minimumAmount)
        : base("MinimumOrderAmount", $"Order amount {amount:C} is below minimum required amount {minimumAmount:C}")
    {
        Amount = amount;
        MinimumAmount = minimumAmount;
    }

    public InvalidOrderAmountException(decimal amount, decimal maximumAmount, string reason)
        : base("MaximumOrderAmount", $"Order amount {amount:C} exceeds maximum allowed amount {maximumAmount:C}: {reason}")
    {
        Amount = amount;
        MaximumAmount = maximumAmount;
    }

    public decimal Amount { get; }
    public decimal? MinimumAmount { get; }
    public decimal? MaximumAmount { get; }
}

/// <summary>
/// Exception thrown when customer credit limit is exceeded
/// </summary>
public class CreditLimitExceededException : OrderBusinessRuleException
{
    public CreditLimitExceededException(Guid customerId, decimal orderAmount, decimal creditLimit, decimal currentBalance)
        : base("CreditLimit", $"Order amount {orderAmount:C} would exceed customer credit limit. Credit limit: {creditLimit:C}, Current balance: {currentBalance:C}")
    {
        CustomerId = customerId;
        OrderAmount = orderAmount;
        CreditLimit = creditLimit;
        CurrentBalance = currentBalance;
    }

    public Guid CustomerId { get; }
    public decimal OrderAmount { get; }
    public decimal CreditLimit { get; }
    public decimal CurrentBalance { get; }
}