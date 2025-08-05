using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.NotificationService.Domain.Entities;

/// <summary>
/// Represents a notification template for different types of notifications
/// </summary>
public class NotificationTemplate : BaseEntity, IAggregateRoot
{
    private readonly List<NotificationQueue> _notifications = new();

    /// <summary>
    /// Template name for identification
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Template description
    /// </summary>
    public string Description { get; private set; }

    /// <summary>
    /// Type of notification (Email, SMS, Push, etc.)
    /// </summary>
    public NotificationTemplateType TemplateType { get; private set; }

    /// <summary>
    /// Subject line for emails or title for other types
    /// </summary>
    public string Subject { get; private set; }

    /// <summary>
    /// Message body template with placeholders
    /// </summary>
    public string Body { get; private set; }

    /// <summary>
    /// HTML body template for emails (optional)
    /// </summary>
    public string? HtmlBody { get; private set; }

    /// <summary>
    /// Template parameters that can be replaced
    /// </summary>
    public string[] Parameters { get; private set; }

    /// <summary>
    /// Default sender information
    /// </summary>
    public string? DefaultSender { get; private set; }

    /// <summary>
    /// Whether the template is currently active
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Language/locale code for the template
    /// </summary>
    public string Language { get; private set; }

    /// <summary>
    /// Category for grouping templates
    /// </summary>
    public string? Category { get; private set; }

    /// <summary>
    /// Template version for tracking changes
    /// </summary>
    public new int Version { get; private set; }

    /// <summary>
    /// JSON configuration for provider-specific settings
    /// </summary>
    public string? ProviderConfig { get; private set; }

    /// <summary>
    /// Read-only collection of notifications using this template
    /// </summary>
    public IReadOnlyList<NotificationQueue> Notifications => _notifications.AsReadOnly();

    // Private constructor for EF Core
    private NotificationTemplate()
    {
        Name = string.Empty;
        Description = string.Empty;
        Subject = string.Empty;
        Body = string.Empty;
        Parameters = Array.Empty<string>();
        Language = "en";
    }

    /// <summary>
    /// Creates a new notification template
    /// </summary>
    public NotificationTemplate(
        string name,
        string description,
        NotificationTemplateType templateType,
        string subject,
        string body,
        string[]? parameters = null,
        string? htmlBody = null,
        string? defaultSender = null,
        string language = "en",
        string? category = null,
        string? providerConfig = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Template name cannot be empty", nameof(name));

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Template description cannot be empty", nameof(description));

        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Template subject cannot be empty", nameof(subject));

        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Template body cannot be empty", nameof(body));

        if (string.IsNullOrWhiteSpace(language))
            throw new ArgumentException("Language cannot be empty", nameof(language));

        Name = name.Trim();
        Description = description.Trim();
        TemplateType = templateType;
        Subject = subject.Trim();
        Body = body.Trim();
        HtmlBody = htmlBody?.Trim();
        Parameters = parameters ?? Array.Empty<string>();
        DefaultSender = defaultSender?.Trim();
        Language = language.Trim().ToLowerInvariant();
        Category = category?.Trim();
        Version = 1;
        ProviderConfig = providerConfig?.Trim();
        IsActive = true;
    }

    /// <summary>
    /// Updates the template content
    /// </summary>
    public void UpdateContent(string subject, string body, string? htmlBody = null, string[]? parameters = null)
    {
        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Template subject cannot be empty", nameof(subject));

        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Template body cannot be empty", nameof(body));

        Subject = subject.Trim();
        Body = body.Trim();
        HtmlBody = htmlBody?.Trim();
        Parameters = parameters ?? Array.Empty<string>();
        Version++;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates template metadata
    /// </summary>
    public void UpdateMetadata(string name, string description, string? category = null, string? defaultSender = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Template name cannot be empty", nameof(name));

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Template description cannot be empty", nameof(description));

        Name = name.Trim();
        Description = description.Trim();
        Category = category?.Trim();
        DefaultSender = defaultSender?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates provider configuration
    /// </summary>
    public void UpdateProviderConfig(string? providerConfig)
    {
        ProviderConfig = providerConfig?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Activates the template
    /// </summary>
    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
        UpdateTimestamp();
    }

    /// <summary>
    /// Deactivates the template
    /// </summary>
    public void Deactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;
        UpdateTimestamp();
    }

    /// <summary>
    /// Creates a new version of the template
    /// </summary>
    public void CreateNewVersion(string subject, string body, string? htmlBody = null, string[]? parameters = null)
    {
        UpdateContent(subject, body, htmlBody, parameters);
        // Version is incremented in UpdateContent
    }

    /// <summary>
    /// Validates if all required parameters are provided
    /// </summary>
    public bool ValidateParameters(Dictionary<string, string> providedParameters)
    {
        if (Parameters == null || Parameters.Length == 0)
            return true;

        return Parameters.All(param => providedParameters.ContainsKey(param) && 
                                     !string.IsNullOrWhiteSpace(providedParameters[param]));
    }

    /// <summary>
    /// Replaces template parameters with actual values
    /// </summary>
    public string ReplaceParameters(string template, Dictionary<string, string> parameters)
    {
        if (string.IsNullOrWhiteSpace(template) || parameters == null || !parameters.Any())
            return template;

        string result = template;
        foreach (var parameter in parameters)
        {
            result = result.Replace($"{{{parameter.Key}}}", parameter.Value);
        }

        return result;
    }

    /// <summary>
    /// Gets the processed subject with parameters replaced
    /// </summary>
    public string GetProcessedSubject(Dictionary<string, string> parameters)
    {
        return ReplaceParameters(Subject, parameters);
    }

    /// <summary>
    /// Gets the processed body with parameters replaced
    /// </summary>
    public string GetProcessedBody(Dictionary<string, string> parameters)
    {
        return ReplaceParameters(Body, parameters);
    }

    /// <summary>
    /// Gets the processed HTML body with parameters replaced
    /// </summary>
    public string? GetProcessedHtmlBody(Dictionary<string, string> parameters)
    {
        return string.IsNullOrWhiteSpace(HtmlBody) ? null : ReplaceParameters(HtmlBody, parameters);
    }
}