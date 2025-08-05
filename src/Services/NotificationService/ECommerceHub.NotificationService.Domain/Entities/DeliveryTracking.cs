using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.NotificationService.Domain.Entities;

/// <summary>
/// Represents delivery tracking information for notifications
/// </summary>
public class DeliveryTracking : BaseEntity
{
    /// <summary>
    /// Reference to the notification
    /// </summary>
    public Guid NotificationId { get; private set; }

    /// <summary>
    /// Delivery status
    /// </summary>
    public DeliveryStatus Status { get; private set; }

    /// <summary>
    /// Provider that handled the delivery
    /// </summary>
    public string Provider { get; private set; }

    /// <summary>
    /// Provider's message ID for tracking
    /// </summary>
    public string? ProviderMessageId { get; private set; }

    /// <summary>
    /// Recipient address
    /// </summary>
    public string RecipientAddress { get; private set; }

    /// <summary>
    /// When the event occurred
    /// </summary>
    public DateTime EventTimestamp { get; private set; }

    /// <summary>
    /// Provider-specific event data
    /// </summary>
    public string? EventData { get; private set; }

    /// <summary>
    /// User agent information (for opens/clicks)
    /// </summary>
    public string? UserAgent { get; private set; }

    /// <summary>
    /// IP address (for opens/clicks)
    /// </summary>
    public string? IpAddress { get; private set; }

    /// <summary>
    /// Location information
    /// </summary>
    public string? Location { get; private set; }

    /// <summary>
    /// Device information (for push notifications)
    /// </summary>
    public string? DeviceInfo { get; private set; }

    /// <summary>
    /// Error message if delivery failed
    /// </summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>
    /// Error code from provider
    /// </summary>
    public string? ErrorCode { get; private set; }

    /// <summary>
    /// Bounce category (for email bounces)
    /// </summary>
    public string? BounceCategory { get; private set; }

    /// <summary>
    /// Bounce subcategory
    /// </summary>
    public string? BounceSubcategory { get; private set; }

    /// <summary>
    /// Navigation property to the notification
    /// </summary>
    public NotificationQueue Notification { get; private set; } = null!;

    // Private constructor for EF Core
    private DeliveryTracking()
    {
        Provider = string.Empty;
        RecipientAddress = string.Empty;
    }

    /// <summary>
    /// Creates a new delivery tracking entry
    /// </summary>
    public DeliveryTracking(
        Guid notificationId,
        DeliveryStatus status,
        string provider,
        string recipientAddress,
        string? providerMessageId = null,
        DateTime? eventTimestamp = null,
        string? eventData = null,
        string? errorMessage = null,
        string? errorCode = null)
    {
        if (notificationId == Guid.Empty)
            throw new ArgumentException("Notification ID cannot be empty", nameof(notificationId));

        if (string.IsNullOrWhiteSpace(provider))
            throw new ArgumentException("Provider cannot be empty", nameof(provider));

        if (string.IsNullOrWhiteSpace(recipientAddress))
            throw new ArgumentException("Recipient address cannot be empty", nameof(recipientAddress));

        NotificationId = notificationId;
        Status = status;
        Provider = provider.Trim();
        RecipientAddress = recipientAddress.Trim();
        ProviderMessageId = providerMessageId?.Trim();
        EventTimestamp = eventTimestamp ?? DateTime.UtcNow;
        EventData = eventData?.Trim();
        ErrorMessage = errorMessage?.Trim();
        ErrorCode = errorCode?.Trim();
    }

    /// <summary>
    /// Updates tracking information for opens/clicks
    /// </summary>
    public void UpdateInteractionInfo(string? userAgent, string? ipAddress, string? location = null)
    {
        UserAgent = userAgent?.Trim();
        IpAddress = ipAddress?.Trim();
        Location = location?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates device information for push notifications
    /// </summary>
    public void UpdateDeviceInfo(string? deviceInfo)
    {
        DeviceInfo = deviceInfo?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates bounce information for failed email deliveries
    /// </summary>
    public void UpdateBounceInfo(string? bounceCategory, string? bounceSubcategory)
    {
        BounceCategory = bounceCategory?.Trim();
        BounceSubcategory = bounceSubcategory?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates event data
    /// </summary>
    public void UpdateEventData(string? eventData)
    {
        EventData = eventData?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if this is a successful delivery
    /// </summary>
    public bool IsSuccessfulDelivery()
    {
        return Status == DeliveryStatus.Delivered;
    }

    /// <summary>
    /// Checks if this is a failed delivery
    /// </summary>
    public bool IsFailedDelivery()
    {
        return Status == DeliveryStatus.Bounced ||
               Status == DeliveryStatus.TemporaryFailure ||
               Status == DeliveryStatus.PermanentFailure;
    }

    /// <summary>
    /// Checks if this is an engagement event
    /// </summary>
    public bool IsEngagementEvent()
    {
        return Status == DeliveryStatus.Opened || Status == DeliveryStatus.Clicked;
    }

    /// <summary>
    /// Checks if this is a complaint/unsubscribe event
    /// </summary>
    public bool IsNegativeEvent()
    {
        return Status == DeliveryStatus.Complained || Status == DeliveryStatus.Unsubscribed;
    }

    /// <summary>
    /// Creates a delivery tracking entry
    /// </summary>
    public static DeliveryTracking CreateDelivered(
        Guid notificationId,
        string provider,
        string recipientAddress,
        string? providerMessageId = null,
        string? eventData = null)
    {
        return new DeliveryTracking(
            notificationId,
            DeliveryStatus.Delivered,
            provider,
            recipientAddress,
            providerMessageId,
            eventData: eventData);
    }

    /// <summary>
    /// Creates a bounce tracking entry
    /// </summary>
    public static DeliveryTracking CreateBounced(
        Guid notificationId,
        string provider,
        string recipientAddress,
        string? providerMessageId = null,
        string? errorMessage = null,
        string? errorCode = null,
        string? bounceCategory = null,
        string? bounceSubcategory = null)
    {
        var tracking = new DeliveryTracking(
            notificationId,
            DeliveryStatus.Bounced,
            provider,
            recipientAddress,
            providerMessageId,
            errorMessage: errorMessage,
            errorCode: errorCode);

        tracking.UpdateBounceInfo(bounceCategory, bounceSubcategory);
        return tracking;
    }

    /// <summary>
    /// Creates an opened tracking entry
    /// </summary>
    public static DeliveryTracking CreateOpened(
        Guid notificationId,
        string provider,
        string recipientAddress,
        string? providerMessageId = null,
        string? userAgent = null,
        string? ipAddress = null,
        string? location = null)
    {
        var tracking = new DeliveryTracking(
            notificationId,
            DeliveryStatus.Opened,
            provider,
            recipientAddress,
            providerMessageId);

        tracking.UpdateInteractionInfo(userAgent, ipAddress, location);
        return tracking;
    }

    /// <summary>
    /// Creates a clicked tracking entry
    /// </summary>
    public static DeliveryTracking CreateClicked(
        Guid notificationId,
        string provider,
        string recipientAddress,
        string? providerMessageId = null,
        string? userAgent = null,
        string? ipAddress = null,
        string? location = null)
    {
        var tracking = new DeliveryTracking(
            notificationId,
            DeliveryStatus.Clicked,
            provider,
            recipientAddress,
            providerMessageId);

        tracking.UpdateInteractionInfo(userAgent, ipAddress, location);
        return tracking;
    }
}