using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.DTOs;

/// <summary>
/// User notification preferences
/// </summary>
public class UserPreferenceDto
{
    public string UserId { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string TimeZone { get; set; } = "UTC";
    public string Language { get; set; } = "en";
    public bool IsOptedOut { get; set; }
    public DateTime? OptedOutAt { get; set; }
    public string? OptOutReason { get; set; }
    public string? QuietHoursStart { get; set; }
    public string? QuietHoursEnd { get; set; }
    public int? MaxNotificationsPerDay { get; set; }
    public List<NotificationAddressDto> Addresses { get; set; } = new();
    public Dictionary<NotificationChannel, bool> ChannelPreferences { get; set; } = new();
    public Dictionary<string, bool> CategoryPreferences { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    // Convenience properties for event handlers
    public bool EmailEnabled => ChannelPreferences.GetValueOrDefault(NotificationChannel.Email, true);
    public bool SmsEnabled => ChannelPreferences.GetValueOrDefault(NotificationChannel.SMS, false);
    public bool PushEnabled => ChannelPreferences.GetValueOrDefault(NotificationChannel.Push, true);
    public bool InAppEnabled => ChannelPreferences.GetValueOrDefault(NotificationChannel.InApp, true);
    
    public string? PhoneNumber => Addresses.FirstOrDefault(a => a.Channel == NotificationChannel.SMS)?.Value;
    public string? EmailAddress => Addresses.FirstOrDefault(a => a.Channel == NotificationChannel.Email)?.Value;
}

/// <summary>
/// Request to save user preferences
/// </summary>
public class SaveUserPreferenceRequestDto
{
    public string? DisplayName { get; set; }
    public string? TimeZone { get; set; }
    public string? Language { get; set; }
    public string? QuietHoursStart { get; set; }
    public string? QuietHoursEnd { get; set; }
    public int? MaxNotificationsPerDay { get; set; }
    public List<NotificationAddressDto>? Addresses { get; set; }
    public Dictionary<NotificationChannel, bool>? ChannelPreferences { get; set; }
    public Dictionary<string, bool>? CategoryPreferences { get; set; }
}

/// <summary>
/// Notification address
/// </summary>
public class NotificationAddressDto
{
    public NotificationChannel Channel { get; set; }
    public string Value { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public DateTime? LastVerifiedAt { get; set; }
}

/// <summary>
/// Request to update notification address
/// </summary>
public class UpdateNotificationAddressRequestDto
{
    public NotificationChannel Channel { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool RequireVerification { get; set; } = true;
}

/// <summary>
/// Request to update channel preference
/// </summary>
public class UpdateChannelPreferenceRequestDto
{
    public NotificationChannel Channel { get; set; }
    public bool Enabled { get; set; }
}

/// <summary>
/// Request to update category preference
/// </summary>
public class UpdateCategoryPreferenceRequestDto
{
    public string Category { get; set; } = string.Empty;
    public bool Enabled { get; set; }
}

/// <summary>
/// Request to opt out user
/// </summary>
public class OptOutRequestDto
{
    public string? Reason { get; set; }
    public List<NotificationChannel>? Channels { get; set; }
    public List<string>? Categories { get; set; }
}

/// <summary>
/// Request to set quiet hours
/// </summary>
public class SetQuietHoursRequestDto
{
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
}

/// <summary>
/// Request to verify notification address
/// </summary>
public class VerifyAddressRequestDto
{
    public NotificationChannel Channel { get; set; }
    public string VerificationCode { get; set; } = string.Empty;
}

/// <summary>
/// Unsubscribe request
/// </summary>
public class UnsubscribeRequestDto
{
    public NotificationChannel Channel { get; set; }
    public string? Category { get; set; }
    public string? Reason { get; set; }
}