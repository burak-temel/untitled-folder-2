namespace ECommerceHub.Shared.Domain.Events.Notifications;

/// <summary>
/// Event published when a notification is successfully sent
/// </summary>
public class NotificationSentEvent : BaseDomainEvent
{
    /// <summary>
    /// Unique identifier for the notification
    /// </summary>
    public Guid NotificationId { get; set; }

    /// <summary>
    /// Order ID associated with the notification (if applicable)
    /// </summary>
    public Guid? OrderId { get; set; }

    /// <summary>
    /// Customer ID who received the notification
    /// </summary>
    public Guid? CustomerId { get; set; }

    /// <summary>
    /// Type of notification (order-confirmation, order-status-update, stock-alert, etc.)
    /// </summary>
    public string NotificationType { get; set; } = string.Empty;

    /// <summary>
    /// Notification channel used (Email, SMS, Push, InApp)
    /// </summary>
    public string Channel { get; set; } = string.Empty;

    /// <summary>
    /// Recipient email address (if email notification)
    /// </summary>
    public string? RecipientEmail { get; set; }

    /// <summary>
    /// Recipient phone number (if SMS notification)
    /// </summary>
    public string? RecipientPhone { get; set; }

    /// <summary>
    /// Template ID used for the notification
    /// </summary>
    public string? TemplateId { get; set; }

    /// <summary>
    /// Subject/title of the notification
    /// </summary>
    public string? Subject { get; set; }

    /// <summary>
    /// Priority level of the notification
    /// </summary>
    public string Priority { get; set; } = "Medium";

    /// <summary>
    /// Correlation ID from the original request
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Provider used to send the notification (SendGrid, Twilio, Firebase, etc.)
    /// </summary>
    public string? Provider { get; set; }

    /// <summary>
    /// Time taken to send the notification in milliseconds
    /// </summary>
    public long DeliveryTimeMs { get; set; }

    /// <summary>
    /// Additional metadata about the notification
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Service that sent the notification
    /// </summary>
    public string ServiceName { get; set; } = "NotificationService";

    /// <summary>
    /// Version of the event schema
    /// </summary>
    public override int EventVersion { get; } = 1;
}