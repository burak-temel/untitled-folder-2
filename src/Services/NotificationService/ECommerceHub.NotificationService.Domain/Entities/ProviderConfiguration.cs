using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.NotificationService.Domain.Entities;

/// <summary>
/// Represents configuration for notification providers
/// </summary>
public class ProviderConfiguration : BaseEntity, IAggregateRoot
{
    /// <summary>
    /// Provider name
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Provider type
    /// </summary>
    public ProviderType ProviderType { get; private set; }

    /// <summary>
    /// Notification channel this provider handles
    /// </summary>
    public NotificationChannel Channel { get; private set; }

    /// <summary>
    /// Whether the provider is currently active
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Provider priority (lower number = higher priority)
    /// </summary>
    public int Priority { get; private set; }

    /// <summary>
    /// Configuration settings as JSON
    /// </summary>
    public string Configuration { get; private set; }

    /// <summary>
    /// Rate limit per minute
    /// </summary>
    public int? RateLimitPerMinute { get; private set; }

    /// <summary>
    /// Rate limit per day
    /// </summary>
    public int? RateLimitPerDay { get; private set; }

    /// <summary>
    /// Maximum retry attempts
    /// </summary>
    public int MaxRetryAttempts { get; private set; }

    /// <summary>
    /// Retry delay in seconds
    /// </summary>
    public int RetryDelaySeconds { get; private set; }

    /// <summary>
    /// Timeout in seconds
    /// </summary>
    public int TimeoutSeconds { get; private set; }

    /// <summary>
    /// Webhook URL for delivery callbacks
    /// </summary>
    public string? WebhookUrl { get; private set; }

    /// <summary>
    /// Webhook secret for verification
    /// </summary>
    public string? WebhookSecret { get; private set; }

    /// <summary>
    /// Health check URL
    /// </summary>
    public string? HealthCheckUrl { get; private set; }

    /// <summary>
    /// Last health check result
    /// </summary>
    public bool? LastHealthCheckResult { get; private set; }

    /// <summary>
    /// Last health check timestamp
    /// </summary>
    public DateTime? LastHealthCheckAt { get; private set; }

    /// <summary>
    /// Additional metadata as JSON
    /// </summary>
    public string? Metadata { get; private set; }

    // Private constructor for EF Core
    private ProviderConfiguration()
    {
        Name = string.Empty;
        Configuration = "{}";
    }

    /// <summary>
    /// Creates a new provider configuration
    /// </summary>
    public ProviderConfiguration(
        string name,
        ProviderType providerType,
        NotificationChannel channel,
        string configuration,
        int priority = 0,
        int maxRetryAttempts = 3,
        int retryDelaySeconds = 30,
        int timeoutSeconds = 30)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Provider name cannot be empty", nameof(name));

        if (string.IsNullOrWhiteSpace(configuration))
            throw new ArgumentException("Configuration cannot be empty", nameof(configuration));

        if (maxRetryAttempts < 0)
            throw new ArgumentException("Max retry attempts cannot be negative", nameof(maxRetryAttempts));

        if (retryDelaySeconds < 0)
            throw new ArgumentException("Retry delay cannot be negative", nameof(retryDelaySeconds));

        if (timeoutSeconds <= 0)
            throw new ArgumentException("Timeout must be positive", nameof(timeoutSeconds));

        Name = name.Trim();
        ProviderType = providerType;
        Channel = channel;
        Configuration = configuration.Trim();
        Priority = priority;
        MaxRetryAttempts = maxRetryAttempts;
        RetryDelaySeconds = retryDelaySeconds;
        TimeoutSeconds = timeoutSeconds;
        IsActive = true;
    }

    /// <summary>
    /// Updates the provider configuration
    /// </summary>
    public void UpdateConfiguration(string configuration, string? metadata = null)
    {
        if (string.IsNullOrWhiteSpace(configuration))
            throw new ArgumentException("Configuration cannot be empty", nameof(configuration));

        Configuration = configuration.Trim();
        if (!string.IsNullOrWhiteSpace(metadata))
            Metadata = metadata.Trim();
        
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates rate limits
    /// </summary>
    public void UpdateRateLimits(int? rateLimitPerMinute, int? rateLimitPerDay)
    {
        if (rateLimitPerMinute.HasValue && rateLimitPerMinute.Value < 0)
            throw new ArgumentException("Rate limit per minute cannot be negative", nameof(rateLimitPerMinute));

        if (rateLimitPerDay.HasValue && rateLimitPerDay.Value < 0)
            throw new ArgumentException("Rate limit per day cannot be negative", nameof(rateLimitPerDay));

        RateLimitPerMinute = rateLimitPerMinute;
        RateLimitPerDay = rateLimitPerDay;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates retry configuration
    /// </summary>
    public void UpdateRetryConfiguration(int maxRetryAttempts, int retryDelaySeconds)
    {
        if (maxRetryAttempts < 0)
            throw new ArgumentException("Max retry attempts cannot be negative", nameof(maxRetryAttempts));

        if (retryDelaySeconds < 0)
            throw new ArgumentException("Retry delay cannot be negative", nameof(retryDelaySeconds));

        MaxRetryAttempts = maxRetryAttempts;
        RetryDelaySeconds = retryDelaySeconds;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates webhook configuration
    /// </summary>
    public void UpdateWebhookConfiguration(string? webhookUrl, string? webhookSecret = null)
    {
        if (!string.IsNullOrWhiteSpace(webhookUrl) && !IsValidUrl(webhookUrl))
            throw new ArgumentException("Invalid webhook URL", nameof(webhookUrl));

        WebhookUrl = webhookUrl?.Trim();
        WebhookSecret = webhookSecret?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Sets the health check URL
    /// </summary>
    public void SetHealthCheckUrl(string? healthCheckUrl)
    {
        if (!string.IsNullOrWhiteSpace(healthCheckUrl) && !IsValidUrl(healthCheckUrl))
            throw new ArgumentException("Invalid health check URL", nameof(healthCheckUrl));

        HealthCheckUrl = healthCheckUrl?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates health check result
    /// </summary>
    public void UpdateHealthCheckResult(bool isHealthy)
    {
        LastHealthCheckResult = isHealthy;
        LastHealthCheckAt = DateTime.UtcNow;
        UpdateTimestamp();
    }

    /// <summary>
    /// Activates the provider
    /// </summary>
    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
        UpdateTimestamp();
    }

    /// <summary>
    /// Deactivates the provider
    /// </summary>
    public void Deactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the provider priority
    /// </summary>
    public void UpdatePriority(int priority)
    {
        Priority = priority;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the timeout setting
    /// </summary>
    public void UpdateTimeout(int timeoutSeconds)
    {
        if (timeoutSeconds <= 0)
            throw new ArgumentException("Timeout must be positive", nameof(timeoutSeconds));

        TimeoutSeconds = timeoutSeconds;
        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if the provider is healthy
    /// </summary>
    public bool IsHealthy()
    {
        if (!IsActive)
            return false;

        if (!LastHealthCheckResult.HasValue)
            return true; // No health check performed yet, assume healthy

        return LastHealthCheckResult.Value;
    }

    /// <summary>
    /// Checks if health check is stale
    /// </summary>
    public bool IsHealthCheckStale(TimeSpan maxAge)
    {
        if (!LastHealthCheckAt.HasValue)
            return true;

        return DateTime.UtcNow - LastHealthCheckAt.Value > maxAge;
    }

    /// <summary>
    /// Gets the configuration value for a specific key
    /// </summary>
    public T? GetConfigurationValue<T>(string key)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(Configuration);
            if (document.RootElement.TryGetProperty(key, out var element))
            {
                return System.Text.Json.JsonSerializer.Deserialize<T>(element.GetRawText());
            }
        }
        catch
        {
            // Ignore JSON parsing errors
        }

        return default;
    }

    /// <summary>
    /// Checks if the provider supports a specific feature
    /// </summary>
    public bool SupportsFeature(string feature)
    {
        var features = GetConfigurationValue<string[]>("supportedFeatures");
        return features?.Contains(feature, StringComparer.OrdinalIgnoreCase) == true;
    }

    private static bool IsValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var result) &&
               (result.Scheme == Uri.UriSchemeHttp || result.Scheme == Uri.UriSchemeHttps);
    }
}