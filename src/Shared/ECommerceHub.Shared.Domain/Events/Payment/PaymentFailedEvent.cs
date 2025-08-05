namespace ECommerceHub.Shared.Domain.Events.Payment;

/// <summary>
/// Event raised when payment processing fails
/// </summary>
public class PaymentFailedEvent : BaseDomainEvent
{
    /// <summary>
    /// Order identifier that failed to be paid
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Customer identifier
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Attempted payment amount
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Currency code
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Payment method that was attempted
    /// </summary>
    public ProcessedPaymentMethod AttemptedPaymentMethod { get; set; } = new();

    /// <summary>
    /// Payment processor used
    /// </summary>
    public string PaymentProcessor { get; set; } = string.Empty;

    /// <summary>
    /// Failure reason from payment processor
    /// </summary>
    public string FailureReason { get; set; } = string.Empty;

    /// <summary>
    /// Error code from payment processor
    /// </summary>
    public string ErrorCode { get; set; } = string.Empty;

    /// <summary>
    /// Category of failure (InsufficientFunds, InvalidCard, NetworkError, etc.)
    /// </summary>
    public string FailureCategory { get; set; } = string.Empty;

    /// <summary>
    /// Whether the failure is retryable
    /// </summary>
    public bool IsRetryable { get; set; }

    /// <summary>
    /// Processor transaction reference (if any)
    /// </summary>
    public string? ProcessorTransactionId { get; set; }

    /// <summary>
    /// Risk assessment score that may have contributed to failure
    /// </summary>
    public decimal? RiskScore { get; set; }

    /// <summary>
    /// Decline reason code from payment processor
    /// </summary>
    public string? DeclineCode { get; set; }

    /// <summary>
    /// Customer-friendly error message
    /// </summary>
    public string CustomerMessage { get; set; } = string.Empty;

    /// <summary>
    /// Suggested actions for the customer
    /// </summary>
    public List<string> SuggestedActions { get; set; } = new();

    /// <summary>
    /// Alternative payment methods that might work
    /// </summary>
    public List<string> AlternativePaymentMethods { get; set; } = new();

    /// <summary>
    /// Number of retry attempts made
    /// </summary>
    public int RetryAttempts { get; set; }

    /// <summary>
    /// Additional processor response data
    /// </summary>
    public Dictionary<string, string> ProcessorData { get; set; } = new();

    /// <summary>
    /// Whether this was a fraud/security related decline
    /// </summary>
    public bool IsFraudRelated { get; set; }
}