using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.NotificationService.Domain.Entities;

/// <summary>
/// Represents a log entry for notification processing events
/// </summary>
public class NotificationLog : BaseEntity
{
    /// <summary>
    /// Notification that this log entry belongs to
    /// </summary>
    public Guid NotificationId { get; private set; }

    /// <summary>
    /// Status at the time of this log entry
    /// </summary>
    public NotificationStatus Status { get; private set; }

    /// <summary>
    /// Provider used for this attempt
    /// </summary>
    public string? Provider { get; private set; }

    /// <summary>
    /// Error message if the attempt failed
    /// </summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>
    /// Additional details about the log event
    /// </summary>
    public string? Details { get; private set; }

    /// <summary>
    /// Timestamp when this event occurred
    /// </summary>
    public DateTime Timestamp { get; private set; }

    /// <summary>
    /// Duration of the operation in milliseconds
    /// </summary>
    public long? DurationMs { get; private set; }

    /// <summary>
    /// HTTP status code if applicable
    /// </summary>
    public int? HttpStatusCode { get; private set; }

    /// <summary>
    /// External provider response
    /// </summary>
    public string? ProviderResponse { get; private set; }

    /// <summary>
    /// Navigation property to the notification
    /// </summary>
    public NotificationQueue Notification { get; private set; } = null!;

    // Private constructor for EF Core
    private NotificationLog()
    {
    }

    /// <summary>
    /// Creates a new notification log entry
    /// </summary>
    public NotificationLog(
        Guid notificationId,
        NotificationStatus status,
        string? provider = null,
        string? errorMessage = null,
        string? details = null,
        long? durationMs = null,
        int? httpStatusCode = null,
        string? providerResponse = null)
    {
        if (notificationId == Guid.Empty)
            throw new ArgumentException("Notification ID cannot be empty", nameof(notificationId));

        NotificationId = notificationId;
        Status = status;
        Provider = provider?.Trim();
        ErrorMessage = errorMessage?.Trim();
        Details = details?.Trim();
        DurationMs = durationMs;
        HttpStatusCode = httpStatusCode;
        ProviderResponse = providerResponse?.Trim();
        Timestamp = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the log entry with additional information
    /// </summary>
    public void UpdateDetails(
        string? details = null,
        long? durationMs = null,
        int? httpStatusCode = null,
        string? providerResponse = null)
    {
        if (!string.IsNullOrWhiteSpace(details))
            Details = details.Trim();
        
        if (durationMs.HasValue)
            DurationMs = durationMs.Value;
        
        if (httpStatusCode.HasValue)
            HttpStatusCode = httpStatusCode.Value;
        
        if (!string.IsNullOrWhiteSpace(providerResponse))
            ProviderResponse = providerResponse.Trim();

        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if this log entry represents a successful operation
    /// </summary>
    public bool IsSuccess()
    {
        return Status == NotificationStatus.Sent;
    }

    /// <summary>
    /// Checks if this log entry represents a failure
    /// </summary>
    public bool IsFailure()
    {
        return Status == NotificationStatus.Failed || !string.IsNullOrWhiteSpace(ErrorMessage);
    }

    /// <summary>
    /// Gets a formatted summary of this log entry
    /// </summary>
    public string GetSummary()
    {
        var summary = $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] {Status}";
        
        if (!string.IsNullOrWhiteSpace(Provider))
            summary += $" via {Provider}";
        
        if (DurationMs.HasValue)
            summary += $" ({DurationMs}ms)";
        
        if (HttpStatusCode.HasValue)
            summary += $" [HTTP {HttpStatusCode}]";
        
        if (!string.IsNullOrWhiteSpace(ErrorMessage))
            summary += $" - Error: {ErrorMessage}";
        else if (!string.IsNullOrWhiteSpace(Details))
            summary += $" - {Details}";

        return summary;
    }

    /// <summary>
    /// Creates a success log entry
    /// </summary>
    public static NotificationLog CreateSuccess(
        Guid notificationId,
        string? provider = null,
        string? details = null,
        long? durationMs = null,
        string? providerResponse = null)
    {
        return new NotificationLog(
            notificationId,
            NotificationStatus.Sent,
            provider,
            null,
            details,
            durationMs,
            200,
            providerResponse);
    }

    /// <summary>
    /// Creates a failure log entry
    /// </summary>
    public static NotificationLog CreateFailure(
        Guid notificationId,
        string errorMessage,
        string? provider = null,
        string? details = null,
        long? durationMs = null,
        int? httpStatusCode = null,
        string? providerResponse = null)
    {
        return new NotificationLog(
            notificationId,
            NotificationStatus.Failed,
            provider,
            errorMessage,
            details,
            durationMs,
            httpStatusCode,
            providerResponse);
    }

    /// <summary>
    /// Creates a processing log entry
    /// </summary>
    public static NotificationLog CreateProcessing(
        Guid notificationId,
        string? provider = null,
        string? details = null)
    {
        return new NotificationLog(
            notificationId,
            NotificationStatus.Processing,
            provider,
            null,
            details);
    }
}