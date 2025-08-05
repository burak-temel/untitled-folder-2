namespace ECommerceHub.Shared.Domain.Events.Commands;

/// <summary>
/// Address data transfer object
/// </summary>
public class AddressDto
{
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
}

/// <summary>
/// Command to process payment for an order
/// </summary>
public class ProcessPaymentCommand : BaseCommand
{
    /// <summary>
    /// Order identifier requesting payment processing
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Payment method details
    /// </summary>
    public PaymentMethodDetails PaymentMethod { get; set; } = new();

    /// <summary>
    /// Amount to charge
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Currency code (USD, EUR, etc.)
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Billing address for payment
    /// </summary>
    public AddressDto BillingAddress { get; set; } = new();

    /// <summary>
    /// List of order items for payment processing
    /// </summary>
    public List<PaymentOrderItem> OrderItems { get; set; } = new();

    /// <summary>
    /// Tax amount included in total
    /// </summary>
    public decimal TaxAmount { get; set; }

    /// <summary>
    /// Shipping cost included in total
    /// </summary>
    public decimal ShippingAmount { get; set; }

    /// <summary>
    /// Discount amount applied
    /// </summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// Payment processor to use (Stripe, PayPal, etc.)
    /// </summary>
    public string PaymentProcessor { get; set; } = string.Empty;

    /// <summary>
    /// Idempotency key to prevent duplicate charges
    /// </summary>
    public string IdempotencyKey { get; set; } = string.Empty;

    /// <summary>
    /// Whether to capture payment immediately or authorize only
    /// </summary>
    public bool CaptureImmediately { get; set; } = true;
}

/// <summary>
/// Payment method details for processing
/// </summary>
public class PaymentMethodDetails
{
    /// <summary>
    /// Payment method type (CreditCard, PayPal, ApplePay, etc.)
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Credit card number (masked/tokenized in production)
    /// </summary>
    public string CardNumber { get; set; } = string.Empty;

    /// <summary>
    /// Card expiry month
    /// </summary>
    public int ExpiryMonth { get; set; }

    /// <summary>
    /// Card expiry year
    /// </summary>
    public int ExpiryYear { get; set; }

    /// <summary>
    /// Card security code
    /// </summary>
    public string SecurityCode { get; set; } = string.Empty;

    /// <summary>
    /// Cardholder name
    /// </summary>
    public string CardholderName { get; set; } = string.Empty;

    /// <summary>
    /// Payment token for secure processing
    /// </summary>
    public string? PaymentToken { get; set; }

    /// <summary>
    /// Saved payment method ID for returning customers
    /// </summary>
    public string? SavedPaymentMethodId { get; set; }
}

/// <summary>
/// Order item details for payment processing
/// </summary>
public class PaymentOrderItem
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product name
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Product SKU
    /// </summary>
    public string ProductSku { get; set; } = string.Empty;

    /// <summary>
    /// Quantity being purchased
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Unit price
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Total price for this item
    /// </summary>
    public decimal TotalPrice { get; set; }

    /// <summary>
    /// Tax amount for this item
    /// </summary>
    public decimal TaxAmount { get; set; }

    /// <summary>
    /// Product category for tax calculation
    /// </summary>
    public string Category { get; set; } = string.Empty;
}