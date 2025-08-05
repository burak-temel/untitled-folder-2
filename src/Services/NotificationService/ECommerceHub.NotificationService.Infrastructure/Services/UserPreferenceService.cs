using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.NotificationService.Infrastructure.Services;

/// <summary>
/// Implementation of user preference service for managing notification preferences
/// </summary>
public class UserPreferenceService : IUserPreferenceService
{
    private readonly ILogger<UserPreferenceService> _logger;
    
    // In-memory cache for demo purposes
    private readonly Dictionary<string, UserPreferenceDto> _userPreferences = new();

    public UserPreferenceService(ILogger<UserPreferenceService> logger)
    {
        _logger = logger;
        
        // Initialize with some default preferences for demo
        InitializeDefaultPreferences();
    }

    public async Task<UserPreferenceDto?> GetUserPreferencesAsync(string userId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting preferences for user {UserId}", userId);

        if (_userPreferences.TryGetValue(userId, out var preferences))
        {
            return preferences;
        }

        // Return default preferences if none exist
        var defaultPreferences = CreateDefaultPreferences(userId);
        _userPreferences[userId] = defaultPreferences;
        
        return defaultPreferences;
    }

    public async Task<UserPreferenceDto> SaveUserPreferencesAsync(string userId, SaveUserPreferenceRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Saving preferences for user {UserId}", userId);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken) ?? CreateDefaultPreferences(userId);

        // Update preferences from request
        if (request.DisplayName != null) preferences.DisplayName = request.DisplayName;
        if (request.TimeZone != null) preferences.TimeZone = request.TimeZone;
        if (request.Language != null) preferences.Language = request.Language;
        if (request.QuietHoursStart != null) preferences.QuietHoursStart = request.QuietHoursStart;
        if (request.QuietHoursEnd != null) preferences.QuietHoursEnd = request.QuietHoursEnd;
        if (request.MaxNotificationsPerDay.HasValue) preferences.MaxNotificationsPerDay = request.MaxNotificationsPerDay;

        if (request.Addresses != null)
        {
            preferences.Addresses = request.Addresses;
        }

        if (request.ChannelPreferences != null)
        {
            foreach (var kvp in request.ChannelPreferences)
            {
                preferences.ChannelPreferences[kvp.Key] = kvp.Value;
            }
        }

        if (request.CategoryPreferences != null)
        {
            foreach (var kvp in request.CategoryPreferences)
            {
                preferences.CategoryPreferences[kvp.Key] = kvp.Value;
            }
        }

        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return preferences;
    }

    public async Task<bool> UpdateNotificationAddressAsync(string userId, NotificationChannel channel, string address, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating {Channel} address for user {UserId}", channel, userId);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        var existingAddress = preferences.Addresses.FirstOrDefault(a => a.Channel == channel);
        if (existingAddress != null)
        {
            existingAddress.Value = address;
            existingAddress.IsVerified = false; // Reset verification when address changes
        }
        else
        {
            preferences.Addresses.Add(new NotificationAddressDto
            {
                Channel = channel,
                Value = address,
                IsVerified = false
            });
        }

        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return true;
    }

    public async Task<bool> RemoveNotificationAddressAsync(string userId, NotificationChannel channel, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Removing {Channel} address for user {UserId}", channel, userId);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        var addressToRemove = preferences.Addresses.FirstOrDefault(a => a.Channel == channel);
        if (addressToRemove != null)
        {
            preferences.Addresses.Remove(addressToRemove);
            preferences.UpdatedAt = DateTime.UtcNow;
            _userPreferences[userId] = preferences;
            return true;
        }

        return false;
    }

    public async Task<bool> UpdateChannelPreferenceAsync(string userId, NotificationChannel channel, bool enabled, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating {Channel} preference to {Enabled} for user {UserId}", channel, enabled, userId);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        preferences.ChannelPreferences[channel] = enabled;
        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return true;
    }

    public async Task<bool> UpdateCategoryPreferenceAsync(string userId, string category, bool enabled, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating {Category} preference to {Enabled} for user {UserId}", category, enabled, userId);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        preferences.CategoryPreferences[category] = enabled;
        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return true;
    }

    public async Task<bool> OptOutUserAsync(string userId, string? reason = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Opting out user {UserId}, reason: {Reason}", userId, reason);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        preferences.IsOptedOut = true;
        preferences.OptedOutAt = DateTime.UtcNow;
        preferences.OptOutReason = reason;
        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return true;
    }

    public async Task<bool> OptInUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Opting in user {UserId}", userId);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        preferences.IsOptedOut = false;
        preferences.OptedOutAt = null;
        preferences.OptOutReason = null;
        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return true;
    }

    public async Task<bool> SetQuietHoursAsync(string userId, string? startTime, string? endTime, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Setting quiet hours for user {UserId}: {StartTime} - {EndTime}", userId, startTime, endTime);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        preferences.QuietHoursStart = startTime;
        preferences.QuietHoursEnd = endTime;
        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return true;
    }

    public async Task<bool> SetMaxNotificationsPerDayAsync(string userId, int? maxNotifications, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Setting max notifications per day for user {UserId}: {MaxNotifications}", userId, maxNotifications);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        preferences.MaxNotificationsPerDay = maxNotifications;
        preferences.UpdatedAt = DateTime.UtcNow;
        _userPreferences[userId] = preferences;

        return true;
    }

    public async Task<bool> CanUserReceiveNotificationAsync(string userId, NotificationChannel channel, string? category = null, CancellationToken cancellationToken = default)
    {
        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return true; // Default to allowing notifications

        // Check if user is opted out
        if (preferences.IsOptedOut) return false;

        // Check channel preferences
        if (!preferences.ChannelPreferences.GetValueOrDefault(channel, true)) return false;

        // Check category preferences if category is specified
        if (!string.IsNullOrEmpty(category) && !preferences.CategoryPreferences.GetValueOrDefault(category, true))
        {
            return false;
        }

        // Check quiet hours (simplified check)
        if (!string.IsNullOrEmpty(preferences.QuietHoursStart) && !string.IsNullOrEmpty(preferences.QuietHoursEnd))
        {
            var currentTime = DateTime.Now.TimeOfDay;
            if (TimeSpan.TryParse(preferences.QuietHoursStart, out var startTime) &&
                TimeSpan.TryParse(preferences.QuietHoursEnd, out var endTime))
            {
                if (startTime <= endTime)
                {
                    // Same day quiet hours
                    if (currentTime >= startTime && currentTime <= endTime) return false;
                }
                else
                {
                    // Overnight quiet hours
                    if (currentTime >= startTime || currentTime <= endTime) return false;
                }
            }
        }

        return true;
    }

    public async Task<List<NotificationAddressDto>> GetUserNotificationAddressesAsync(string userId, CancellationToken cancellationToken = default)
    {
        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        return preferences?.Addresses ?? new List<NotificationAddressDto>();
    }

    public async Task<bool> HandleUnsubscribeAsync(string userId, NotificationChannel channel, string? category = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Handling unsubscribe for user {UserId}, channel {Channel}, category {Category}", 
            userId, channel, category);

        if (!string.IsNullOrEmpty(category))
        {
            return await UpdateCategoryPreferenceAsync(userId, category, false, cancellationToken);
        }
        else
        {
            return await UpdateChannelPreferenceAsync(userId, channel, false, cancellationToken);
        }
    }

    public async Task<bool> VerifyNotificationAddressAsync(string userId, NotificationChannel channel, string verificationCode, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Verifying {Channel} address for user {UserId} with code {VerificationCode}", 
            channel, userId, verificationCode);

        var preferences = await GetUserPreferencesAsync(userId, cancellationToken);
        if (preferences == null) return false;

        var address = preferences.Addresses.FirstOrDefault(a => a.Channel == channel);
        if (address != null)
        {
            // For demo purposes, accept any verification code
            address.IsVerified = true;
            address.LastVerifiedAt = DateTime.UtcNow;
            preferences.UpdatedAt = DateTime.UtcNow;
            _userPreferences[userId] = preferences;
            return true;
        }

        return false;
    }

    public async Task<bool> SendAddressVerificationAsync(string userId, NotificationChannel channel, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Sending verification for {Channel} address for user {UserId}", channel, userId);

        // For demo purposes, just log that verification was sent
        return true;
    }

    private void InitializeDefaultPreferences()
    {
        // Add some sample user preferences for demo
        var sampleUsers = new[]
        {
            "123e4567-e89b-12d3-a456-426614174000",
            "987fcdeb-51a2-43d1-b456-426614174001"
        };

        foreach (var userId in sampleUsers)
        {
            _userPreferences[userId] = CreateDefaultPreferences(userId);
        }
    }

    private UserPreferenceDto CreateDefaultPreferences(string userId)
    {
        return new UserPreferenceDto
        {
            UserId = userId,
            DisplayName = $"User {userId[..8]}",
            TimeZone = "UTC",
            Language = "en",
            IsOptedOut = false,
            ChannelPreferences = new Dictionary<NotificationChannel, bool>
            {
                { NotificationChannel.Email, true },
                { NotificationChannel.SMS, false },
                { NotificationChannel.Push, true },
                { NotificationChannel.InApp, true }
            },
            CategoryPreferences = new Dictionary<string, bool>
            {
                { "order_updates", true },
                { "inventory_updates", true },
                { "marketing", false },
                { "system_notifications", true }
            },
            Addresses = new List<NotificationAddressDto>
            {
                new()
                {
                    Channel = NotificationChannel.Email,
                    Value = $"user{userId[..8]}@example.com",
                    IsVerified = true,
                    LastVerifiedAt = DateTime.UtcNow.AddDays(-30)
                }
            },
            CreatedAt = DateTime.UtcNow.AddDays(-30),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
    }
}