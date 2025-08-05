using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.NotificationService.Domain.ValueObjects;
using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.NotificationService.Domain.Entities;

/// <summary>
/// Represents user notification preferences
/// </summary>
public class UserPreference : BaseEntity, IAggregateRoot
{
    private readonly List<NotificationAddress> _addresses = new();
    private readonly Dictionary<NotificationChannel, bool> _channelPreferences = new();
    private readonly Dictionary<string, bool> _categoryPreferences = new();

    /// <summary>
    /// User identifier
    /// </summary>
    public string UserId { get; private set; }

    /// <summary>
    /// User's display name
    /// </summary>
    public string? DisplayName { get; private set; }

    /// <summary>
    /// User's timezone for scheduling notifications
    /// </summary>
    public string TimeZone { get; private set; }

    /// <summary>
    /// User's preferred language
    /// </summary>
    public string Language { get; private set; }

    /// <summary>
    /// Whether the user has opted out of all notifications
    /// </summary>
    public bool IsOptedOut { get; private set; }

    /// <summary>
    /// When the user opted out
    /// </summary>
    public DateTime? OptedOutAt { get; private set; }

    /// <summary>
    /// Reason for opting out
    /// </summary>
    public string? OptOutReason { get; private set; }

    /// <summary>
    /// Quiet hours start time (24-hour format, e.g., "22:00")
    /// </summary>
    public string? QuietHoursStart { get; private set; }

    /// <summary>
    /// Quiet hours end time (24-hour format, e.g., "08:00")
    /// </summary>
    public string? QuietHoursEnd { get; private set; }

    /// <summary>
    /// Maximum number of notifications per day
    /// </summary>
    public int? MaxNotificationsPerDay { get; private set; }

    /// <summary>
    /// Read-only collection of notification addresses
    /// </summary>
    public IReadOnlyList<NotificationAddress> Addresses => _addresses.AsReadOnly();

    /// <summary>
    /// Read-only dictionary of channel preferences
    /// </summary>
    public IReadOnlyDictionary<NotificationChannel, bool> ChannelPreferences => _channelPreferences.AsReadOnly();

    /// <summary>
    /// Read-only dictionary of category preferences
    /// </summary>
    public IReadOnlyDictionary<string, bool> CategoryPreferences => _categoryPreferences.AsReadOnly();

    // Private constructor for EF Core
    private UserPreference()
    {
        UserId = string.Empty;
        TimeZone = "UTC";
        Language = "en";
    }

    /// <summary>
    /// Creates a new user preference
    /// </summary>
    public UserPreference(
        string userId,
        string? displayName = null,
        string timeZone = "UTC",
        string language = "en")
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID cannot be empty", nameof(userId));

        if (string.IsNullOrWhiteSpace(timeZone))
            throw new ArgumentException("Timezone cannot be empty", nameof(timeZone));

        if (string.IsNullOrWhiteSpace(language))
            throw new ArgumentException("Language cannot be empty", nameof(language));

        UserId = userId.Trim();
        DisplayName = displayName?.Trim();
        TimeZone = timeZone.Trim();
        Language = language.Trim().ToLowerInvariant();

        // Initialize with default preferences
        SetDefaultChannelPreferences();
    }

    /// <summary>
    /// Adds a notification address
    /// </summary>
    public void AddAddress(NotificationAddress address)
    {
        if (address == null)
            throw new ArgumentNullException(nameof(address));

        // Remove existing address for the same channel
        _addresses.RemoveAll(a => a.Channel == address.Channel);
        _addresses.Add(address);
        UpdateTimestamp();
    }

    /// <summary>
    /// Removes a notification address
    /// </summary>
    public void RemoveAddress(NotificationChannel channel)
    {
        var removed = _addresses.RemoveAll(a => a.Channel == channel);
        if (removed > 0)
            UpdateTimestamp();
    }

    /// <summary>
    /// Gets the address for a specific channel
    /// </summary>
    public NotificationAddress? GetAddress(NotificationChannel channel)
    {
        return _addresses.FirstOrDefault(a => a.Channel == channel);
    }

    /// <summary>
    /// Sets channel preference
    /// </summary>
    public void SetChannelPreference(NotificationChannel channel, bool enabled)
    {
        _channelPreferences[channel] = enabled;
        UpdateTimestamp();
    }

    /// <summary>
    /// Sets category preference
    /// </summary>
    public void SetCategoryPreference(string category, bool enabled)
    {
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category cannot be empty", nameof(category));

        _categoryPreferences[category.Trim().ToLowerInvariant()] = enabled;
        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if a channel is enabled
    /// </summary>
    public bool IsChannelEnabled(NotificationChannel channel)
    {
        if (IsOptedOut)
            return false;

        return _channelPreferences.GetValueOrDefault(channel, true);
    }

    /// <summary>
    /// Checks if a category is enabled
    /// </summary>
    public bool IsCategoryEnabled(string category)
    {
        if (IsOptedOut)
            return false;

        if (string.IsNullOrWhiteSpace(category))
            return true;

        return _categoryPreferences.GetValueOrDefault(category.Trim().ToLowerInvariant(), true);
    }

    /// <summary>
    /// Opts the user out of all notifications
    /// </summary>
    public void OptOut(string? reason = null)
    {
        if (IsOptedOut)
            return;

        IsOptedOut = true;
        OptedOutAt = DateTime.UtcNow;
        OptOutReason = reason?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Opts the user back in to notifications
    /// </summary>
    public void OptIn()
    {
        if (!IsOptedOut)
            return;

        IsOptedOut = false;
        OptedOutAt = null;
        OptOutReason = null;
        UpdateTimestamp();
    }

    /// <summary>
    /// Sets quiet hours
    /// </summary>
    public void SetQuietHours(string? startTime, string? endTime)
    {
        if (!string.IsNullOrWhiteSpace(startTime) && !IsValidTimeFormat(startTime))
            throw new ArgumentException("Invalid start time format. Use HH:mm format.", nameof(startTime));

        if (!string.IsNullOrWhiteSpace(endTime) && !IsValidTimeFormat(endTime))
            throw new ArgumentException("Invalid end time format. Use HH:mm format.", nameof(endTime));

        QuietHoursStart = startTime?.Trim();
        QuietHoursEnd = endTime?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Sets maximum notifications per day
    /// </summary>
    public void SetMaxNotificationsPerDay(int? maxNotifications)
    {
        if (maxNotifications.HasValue && maxNotifications.Value < 0)
            throw new ArgumentException("Max notifications per day cannot be negative", nameof(maxNotifications));

        MaxNotificationsPerDay = maxNotifications;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates user information
    /// </summary>
    public void UpdateUserInfo(string? displayName, string? timeZone, string? language)
    {
        if (!string.IsNullOrWhiteSpace(displayName))
            DisplayName = displayName.Trim();

        if (!string.IsNullOrWhiteSpace(timeZone))
            TimeZone = timeZone.Trim();

        if (!string.IsNullOrWhiteSpace(language))
            Language = language.Trim().ToLowerInvariant();

        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if the current time is within quiet hours
    /// </summary>
    public bool IsInQuietHours(DateTime currentTime)
    {
        if (string.IsNullOrWhiteSpace(QuietHoursStart) || string.IsNullOrWhiteSpace(QuietHoursEnd))
            return false;

        var startTime = TimeSpan.Parse(QuietHoursStart);
        var endTime = TimeSpan.Parse(QuietHoursEnd);
        var currentTimeSpan = currentTime.TimeOfDay;

        // Handle quiet hours that span midnight
        if (startTime <= endTime)
        {
            return currentTimeSpan >= startTime && currentTimeSpan <= endTime;
        }
        else
        {
            return currentTimeSpan >= startTime || currentTimeSpan <= endTime;
        }
    }

    /// <summary>
    /// Checks if notifications are allowed for the given channel and category
    /// </summary>
    public bool CanReceiveNotification(NotificationChannel channel, string? category = null)
    {
        if (IsOptedOut)
            return false;

        if (!IsChannelEnabled(channel))
            return false;

        if (!string.IsNullOrWhiteSpace(category) && !IsCategoryEnabled(category))
            return false;

        return true;
    }

    private void SetDefaultChannelPreferences()
    {
        foreach (var channel in Enum.GetValues<NotificationChannel>())
        {
            _channelPreferences[channel] = true;
        }
    }

    private static bool IsValidTimeFormat(string time)
    {
        return TimeSpan.TryParseExact(time, @"hh\:mm", null, out _);
    }
}