namespace ECommerceHub.NotificationService.Domain.Enums;

/// <summary>
/// Types of notification providers
/// </summary>
public enum ProviderType
{
    /// <summary>
    /// SendGrid email provider
    /// </summary>
    SendGrid = 0,

    /// <summary>
    /// SMTP email provider
    /// </summary>
    SMTP = 1,

    /// <summary>
    /// Twilio SMS provider
    /// </summary>
    Twilio = 2,

    /// <summary>
    /// Firebase push notification provider
    /// </summary>
    Firebase = 3,

    /// <summary>
    /// Apple Push Notification Service
    /// </summary>
    APNS = 4,

    /// <summary>
    /// HTTP webhook provider
    /// </summary>
    Webhook = 5,

    /// <summary>
    /// Custom provider implementation
    /// </summary>
    Custom = 6
}