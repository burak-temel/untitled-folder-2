using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Base interface for notification providers
/// </summary>
public interface INotificationProvider
{
    /// <summary>
    /// Provider name
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Supported notification channel
    /// </summary>
    NotificationChannel Channel { get; }

    /// <summary>
    /// Provider type
    /// </summary>
    ProviderType ProviderType { get; }

    /// <summary>
    /// Whether the provider is currently available
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Sends a notification
    /// </summary>
    Task<NotificationProviderResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates the provider configuration
    /// </summary>
    Task<bool> ValidateConfigurationAsync(Dictionary<string, object> configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Performs health check
    /// </summary>
    Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets provider capabilities
    /// </summary>
    ProviderCapabilities GetCapabilities();
}

/// <summary>
/// Email-specific notification provider
/// </summary>
public interface IEmailProvider : INotificationProvider
{
    /// <summary>
    /// Sends an email notification
    /// </summary>
    Task<NotificationProviderResult> SendEmailAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>
/// SMS-specific notification provider
/// </summary>
public interface ISmsProvider : INotificationProvider
{
    /// <summary>
    /// Sends an SMS notification
    /// </summary>
    Task<NotificationProviderResult> SendSmsAsync(SmsMessage message, CancellationToken cancellationToken = default);
}

/// <summary>
/// Push notification provider
/// </summary>
public interface IPushProvider : INotificationProvider
{
    /// <summary>
    /// Sends a push notification
    /// </summary>
    Task<NotificationProviderResult> SendPushNotificationAsync(PushMessage message, CancellationToken cancellationToken = default);
}

/// <summary>
/// Webhook notification provider
/// </summary>
public interface IWebhookProvider : INotificationProvider
{
    /// <summary>
    /// Sends a webhook notification
    /// </summary>
    Task<NotificationProviderResult> SendWebhookAsync(WebhookMessage message, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result from notification provider
/// </summary>
public class NotificationProviderResult
{
    public bool IsSuccess { get; set; }
    public string? ExternalId { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
    public TimeSpan Duration { get; set; }
    public int? HttpStatusCode { get; set; }

    public static NotificationProviderResult Success(string? externalId = null, Dictionary<string, object>? metadata = null, TimeSpan? duration = null)
    {
        return new NotificationProviderResult
        {
            IsSuccess = true,
            ExternalId = externalId,
            Metadata = metadata,
            Duration = duration ?? TimeSpan.Zero,
            HttpStatusCode = 200
        };
    }

    public static NotificationProviderResult Failure(string errorMessage, string? errorCode = null, int? httpStatusCode = null, Dictionary<string, object>? metadata = null, TimeSpan? duration = null)
    {
        return new NotificationProviderResult
        {
            IsSuccess = false,
            ErrorMessage = errorMessage,
            ErrorCode = errorCode,
            HttpStatusCode = httpStatusCode,
            Metadata = metadata,
            Duration = duration ?? TimeSpan.Zero
        };
    }
}

/// <summary>
/// Provider capabilities
/// </summary>
public class ProviderCapabilities
{
    public bool SupportsHtml { get; set; }
    public bool SupportsAttachments { get; set; }
    public bool SupportsScheduling { get; set; }
    public bool SupportsDeliveryTracking { get; set; }
    public bool SupportsWebhooks { get; set; }
    public bool SupportsBulkSending { get; set; }
    public int? MaxRecipientsPerRequest { get; set; }
    public int? MaxMessageSize { get; set; }
    public List<string> SupportedFeatures { get; set; } = new();
}

/// <summary>
/// Base notification message
/// </summary>
public abstract class NotificationMessage
{
    public string RecipientAddress { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Dictionary<string, object>? Metadata { get; set; }
    public string? TrackingId { get; set; }
}

/// <summary>
/// Email message
/// </summary>
public class EmailMessage : NotificationMessage
{
    public string? HtmlBody { get; set; }
    public string? SenderEmail { get; set; }
    public string? SenderName { get; set; }
    public string? ReplyToEmail { get; set; }
    public List<EmailAttachment> Attachments { get; set; } = new();
    public List<string> CcAddresses { get; set; } = new();
    public List<string> BccAddresses { get; set; } = new();
    public Dictionary<string, string> Headers { get; set; } = new();
}

/// <summary>
/// SMS message
/// </summary>
public class SmsMessage : NotificationMessage
{
    public string? SenderId { get; set; }
    public bool IsUnicode { get; set; }
    public DateTime? ScheduledAt { get; set; }
}

/// <summary>
/// Push notification message
/// </summary>
public class PushMessage : NotificationMessage
{
    public string? ImageUrl { get; set; }
    public string? ClickAction { get; set; }
    public Dictionary<string, string> Data { get; set; } = new();
    public string? Sound { get; set; }
    public int? Badge { get; set; }
    public string? Category { get; set; }
    public bool? ContentAvailable { get; set; }
    public bool? MutableContent { get; set; }
}

/// <summary>
/// Webhook message
/// </summary>
public class WebhookMessage : NotificationMessage
{
    public string WebhookUrl { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = "POST";
    public Dictionary<string, string> Headers { get; set; } = new();
    public object? Payload { get; set; }
    public string? ContentType { get; set; } = "application/json";
    public int TimeoutSeconds { get; set; } = 30;
}

/// <summary>
/// Email attachment
/// </summary>
public class EmailAttachment
{
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = "application/octet-stream";
    public bool IsInline { get; set; }
    public string? ContentId { get; set; }
}