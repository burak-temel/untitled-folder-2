namespace ECommerceHub.Shared.Domain.Events.Orders;

/// <summary>
/// Event raised when a new order is created
/// </summary>
public class OrderCreatedEvent : BaseDomainEvent
{
    /// <summary>
    /// Unique identifier of the order
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier who placed the order
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Customer email for notifications
    /// </summary>
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>
    /// Customer name for notifications
    /// </summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// List of ordered items
    /// </summary>
    public List<OrderItemDto> Items { get; set; } = new();

    /// <summary>
    /// Total order amount
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Order status at creation
    /// </summary>
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Shipping address
    /// </summary>
    public AddressDto? ShippingAddress { get; set; }

    /// <summary>
    /// Payment method information
    /// </summary>
    public PaymentMethodDto? PaymentMethod { get; set; }
}

/// <summary>
/// Order item data transfer object
/// </summary>
public class OrderItemDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

/// <summary>
/// Address data transfer object
/// </summary>
public class AddressDto
{
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}

/// <summary>
/// Payment method data transfer object
/// </summary>
public class PaymentMethodDto
{
    public string Type { get; set; } = string.Empty; // CreditCard, PayPal, etc.
    public string Last4Digits { get; set; } = string.Empty;
    public string CardBrand { get; set; } = string.Empty;
}