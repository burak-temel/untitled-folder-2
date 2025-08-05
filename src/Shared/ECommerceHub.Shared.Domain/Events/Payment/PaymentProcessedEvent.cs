namespace ECommerceHub.Shared.Domain.Events.Payment;

/// <summary>
/// Event raised when payment has been successfully processed
/// </summary>
public class PaymentProcessedEvent : BaseDomainEvent
{
    /// <summary>
    /// Order identifier that was paid for
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Unique payment transaction identifier
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// Payment processor transaction reference
    /// </summary>
    public string ProcessorTransactionId { get; set; } = string.Empty;

    /// <summary>
    /// Amount that was charged
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Payment method used
    /// </summary>
    public ProcessedPaymentMethod PaymentMethod { get; set; } = new();

    /// <summary>
    /// Payment processor used (Stripe, PayPal, etc.)
    /// </summary>
    public string PaymentProcessor { get; set; } = string.Empty;

    /// <summary>
    /// Processing fee charged by processor
    /// </summary>
    public decimal ProcessingFee { get; set; }

    /// <summary>
    /// Net amount received after fees
    /// </summary>
    public decimal NetAmount { get; set; }

    /// <summary>
    /// Authorization code from payment processor
    /// </summary>
    public string AuthorizationCode { get; set; } = string.Empty;

    /// <summary>
    /// Whether payment was captured immediately or just authorized
    /// </summary>
    public bool WasCaptured { get; set; }

    /// <summary>
    /// Risk assessment score from payment processor
    /// </summary>
    public decimal? RiskScore { get; set; }

    /// <summary>
    /// Additional processor response data
    /// </summary>
    public Dictionary<string, string> ProcessorData { get; set; } = new();

    /// <summary>
    /// Receipt URL or reference
    /// </summary>
    public string? ReceiptUrl { get; set; }
}

/// <summary>
/// Processed payment method information (sanitized for security)
/// </summary>
public class ProcessedPaymentMethod
{
    /// <summary>
    /// Payment method type
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Last 4 digits of card (if applicable)
    /// </summary>
    public string Last4Digits { get; set; } = string.Empty;

    /// <summary>
    /// Card brand (Visa, MasterCard, etc.)
    /// </summary>
    public string CardBrand { get; set; } = string.Empty;

    /// <summary>
    /// Card expiry month
    /// </summary>
    public int? ExpiryMonth { get; set; }

    /// <summary>
    /// Card expiry year
    /// </summary>
    public int? ExpiryYear { get; set; }

    /// <summary>
    /// Cardholder name
    /// </summary>
    public string CardholderName { get; set; } = string.Empty;

    /// <summary>
    /// Country of issued payment method
    /// </summary>
    public string? Country { get; set; }

    /// <summary>
    /// Bank name (if available)
    /// </summary>
    public string? BankName { get; set; }
}