using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.NotificationService.Domain.Entities;

/// <summary>
/// Represents a notification in the queue waiting to be sent
/// </summary>
public class NotificationQueue : BaseEntity
{
    private readonly List<NotificationLog> _logs = new();

    /// <summary>
    /// Recipient identifier (email, phone number, user ID, etc.)
    /// </summary>
    public string RecipientId { get; private set; }

    /// <summary>
    /// Recipient name for personalization
    /// </summary>
    public string? RecipientName { get; private set; }

    /// <summary>
    /// Template used for this notification
    /// </summary>
    public Guid TemplateId { get; private set; }

    /// <summary>
    /// Template parameters as JSON
    /// </summary>
    public string Parameters { get; private set; }

    /// <summary>
    /// Current status of the notification
    /// </summary>
    public NotificationStatus Status { get; private set; }

    /// <summary>
    /// Priority level for processing order
    /// </summary>
    public NotificationPriority Priority { get; private set; }

    /// <summary>
    /// When the notification is scheduled to be sent
    /// </summary>
    public DateTime ScheduledAt { get; private set; }

    /// <summary>
    /// When the notification was actually sent
    /// </summary>
    public DateTime? SentAt { get; private set; }

    /// <summary>
    /// Number of retry attempts
    /// </summary>
    public int RetryCount { get; private set; }

    /// <summary>
    /// Maximum number of retry attempts allowed
    /// </summary>
    public int MaxRetryAttempts { get; private set; }

    /// <summary>
    /// When to attempt the next retry
    /// </summary>
    public DateTime? NextRetryAt { get; private set; }

    /// <summary>
    /// Error message from the last failed attempt
    /// </summary>
    public string? LastErrorMessage { get; private set; }

    /// <summary>
    /// External provider used for sending (e.g., SendGrid, Twilio)
    /// </summary>
    public string? Provider { get; private set; }

    /// <summary>
    /// External provider's message ID for tracking
    /// </summary>
    public string? ProviderMessageId { get; private set; }

    /// <summary>
    /// Additional metadata as JSON
    /// </summary>
    public string? Metadata { get; private set; }

    /// <summary>
    /// Reference to the entity that triggered this notification
    /// </summary>
    public string? ReferenceId { get; private set; }

    /// <summary>
    /// Type of entity that triggered this notification
    /// </summary>
    public string? ReferenceType { get; private set; }

    /// <summary>
    /// Navigation property to the notification template
    /// </summary>
    public NotificationTemplate Template { get; private set; } = null!;

    /// <summary>
    /// Read-only collection of notification logs
    /// </summary>
    public IReadOnlyList<NotificationLog> Logs => _logs.AsReadOnly();

    // Private constructor for EF Core
    private NotificationQueue()
    {
        RecipientId = string.Empty;
        Parameters = "{}";
    }

    /// <summary>
    /// Creates a new notification queue entry
    /// </summary>
    public NotificationQueue(
        string recipientId,
        Guid templateId,
        string parameters,
        NotificationPriority priority = NotificationPriority.Normal,
        DateTime? scheduledAt = null,
        string? recipientName = null,
        int maxRetryAttempts = 3,
        string? referenceId = null,
        string? referenceType = null,
        string? metadata = null)
    {
        if (string.IsNullOrWhiteSpace(recipientId))
            throw new ArgumentException("Recipient ID cannot be empty", nameof(recipientId));

        if (templateId == Guid.Empty)
            throw new ArgumentException("Template ID cannot be empty", nameof(templateId));

        if (string.IsNullOrWhiteSpace(parameters))
            throw new ArgumentException("Parameters cannot be empty", nameof(parameters));

        if (maxRetryAttempts < 0)
            throw new ArgumentException("Max retry attempts cannot be negative", nameof(maxRetryAttempts));

        RecipientId = recipientId.Trim();
        RecipientName = recipientName?.Trim();
        TemplateId = templateId;
        Parameters = parameters.Trim();
        Priority = priority;
        ScheduledAt = scheduledAt ?? DateTime.UtcNow;
        MaxRetryAttempts = maxRetryAttempts;
        ReferenceId = referenceId?.Trim();
        ReferenceType = referenceType?.Trim();
        Metadata = metadata?.Trim();
        Status = scheduledAt.HasValue && scheduledAt.Value > DateTime.UtcNow 
            ? NotificationStatus.Scheduled 
            : NotificationStatus.Pending;
        RetryCount = 0;
    }

    /// <summary>
    /// Marks the notification as being processed
    /// </summary>
    public void MarkAsProcessing(string? provider = null)
    {
        if (Status != NotificationStatus.Pending && Status != NotificationStatus.Scheduled)
            throw new InvalidOperationException($"Cannot mark notification as processing when status is {Status}");

        Status = NotificationStatus.Processing;
        Provider = provider?.Trim();
        UpdateTimestamp();

        AddLog(NotificationStatus.Processing, $"Started processing with provider: {provider}");
    }

    /// <summary>
    /// Marks the notification as sent successfully
    /// </summary>
    public void MarkAsSent(string? providerMessageId = null, string? provider = null)
    {
        if (Status != NotificationStatus.Processing)
            throw new InvalidOperationException($"Cannot mark notification as sent when status is {Status}");

        Status = NotificationStatus.Sent;
        SentAt = DateTime.UtcNow;
        ProviderMessageId = providerMessageId?.Trim();
        if (!string.IsNullOrWhiteSpace(provider))
            Provider = provider.Trim();
        
        UpdateTimestamp();

        AddLog(NotificationStatus.Sent, $"Successfully sent via {Provider}. Provider Message ID: {ProviderMessageId}");
    }

    /// <summary>
    /// Marks the notification as failed and schedules retry if applicable
    /// </summary>
    public void MarkAsFailed(string errorMessage, TimeSpan? retryDelay = null)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
            throw new ArgumentException("Error message cannot be empty", nameof(errorMessage));

        LastErrorMessage = errorMessage.Trim();
        RetryCount++;

        if (RetryCount <= MaxRetryAttempts && retryDelay.HasValue)
        {
            Status = NotificationStatus.Retried;
            NextRetryAt = DateTime.UtcNow.Add(retryDelay.Value);
            AddLog(NotificationStatus.Retried, $"Attempt {RetryCount} failed: {errorMessage}. Next retry at: {NextRetryAt}");
        }
        else
        {
            Status = NotificationStatus.Failed;
            NextRetryAt = null;
            AddLog(NotificationStatus.Failed, $"Final attempt {RetryCount} failed: {errorMessage}. Max retries exceeded.");
        }

        UpdateTimestamp();
    }

    /// <summary>
    /// Cancels the notification
    /// </summary>
    public void Cancel(string? reason = null)
    {
        if (Status == NotificationStatus.Sent)
            throw new InvalidOperationException("Cannot cancel a notification that has already been sent");

        if (Status == NotificationStatus.Cancelled)
            return;

        Status = NotificationStatus.Cancelled;
        UpdateTimestamp();

        AddLog(NotificationStatus.Cancelled, reason ?? "Notification cancelled");
    }

    /// <summary>
    /// Reschedules the notification for a different time
    /// </summary>
    public void Reschedule(DateTime newScheduledTime)
    {
        if (newScheduledTime <= DateTime.UtcNow)
            throw new ArgumentException("Scheduled time must be in the future", nameof(newScheduledTime));

        if (Status == NotificationStatus.Sent)
            throw new InvalidOperationException("Cannot reschedule a notification that has already been sent");

        ScheduledAt = newScheduledTime;
        Status = NotificationStatus.Scheduled;
        RetryCount = 0;
        NextRetryAt = null;
        LastErrorMessage = null;
        UpdateTimestamp();

        AddLog(NotificationStatus.Scheduled, $"Rescheduled to: {newScheduledTime}");
    }

    /// <summary>
    /// Resets the notification to pending status for retry
    /// </summary>
    public void ResetForRetry()
    {
        if (Status == NotificationStatus.Sent)
            throw new InvalidOperationException("Cannot reset a notification that has already been sent");

        Status = NotificationStatus.Pending;
        NextRetryAt = null;
        UpdateTimestamp();

        AddLog(NotificationStatus.Pending, "Reset for manual retry");
    }

    /// <summary>
    /// Updates the notification metadata
    /// </summary>
    public void UpdateMetadata(string? metadata)
    {
        Metadata = metadata?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if the notification is ready to be processed
    /// </summary>
    public bool IsReadyToProcess()
    {
        return (Status == NotificationStatus.Pending || 
                (Status == NotificationStatus.Retried && NextRetryAt.HasValue && NextRetryAt.Value <= DateTime.UtcNow) ||
                (Status == NotificationStatus.Scheduled && ScheduledAt <= DateTime.UtcNow));
    }

    /// <summary>
    /// Checks if the notification can be retried
    /// </summary>
    public bool CanRetry()
    {
        return Status == NotificationStatus.Failed && RetryCount < MaxRetryAttempts;
    }

    private void AddLog(NotificationStatus status, string? message = null)
    {
        var log = new NotificationLog(Id, status, Provider, message);
        _logs.Add(log);
    }
}