using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.DTOs;

/// <summary>
/// Request to create a template
/// </summary>
public class CreateTemplateRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public NotificationTemplateType TemplateType { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public List<string> Parameters { get; set; } = new();
    public string? DefaultSender { get; set; }
    public string Language { get; set; } = "en";
    public string? Category { get; set; }
    public Dictionary<string, object>? ProviderConfig { get; set; }
}

/// <summary>
/// Request to update a template
/// </summary>
public class UpdateTemplateRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public List<string> Parameters { get; set; } = new();
    public string? DefaultSender { get; set; }
    public string? Category { get; set; }
    public Dictionary<string, object>? ProviderConfig { get; set; }
}

/// <summary>
/// Request to create a new template version
/// </summary>
public class CreateTemplateVersionRequestDto
{
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public List<string> Parameters { get; set; } = new();
    public string? VersionNotes { get; set; }
}

/// <summary>
/// Template response
/// </summary>
public class TemplateResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public NotificationTemplateType TemplateType { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public List<string> Parameters { get; set; } = new();
    public string? DefaultSender { get; set; }
    public bool IsActive { get; set; }
    public string Language { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int Version { get; set; }
    public Dictionary<string, object>? ProviderConfig { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Template preview
/// </summary>
public class TemplatePreviewDto
{
    public string ProcessedSubject { get; set; } = string.Empty;
    public string ProcessedBody { get; set; } = string.Empty;
    public string? ProcessedHtmlBody { get; set; }
    public List<string> MissingParameters { get; set; } = new();
    public List<string> UnusedParameters { get; set; } = new();
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
}

/// <summary>
/// Template validation result
/// </summary>
public class TemplateValidationDto
{
    public bool IsValid { get; set; }
    public List<TemplateValidationErrorDto> Errors { get; set; } = new();
    public List<string> ExtractedParameters { get; set; } = new();
}

/// <summary>
/// Template validation error
/// </summary>
public class TemplateValidationErrorDto
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int? Line { get; set; }
    public int? Column { get; set; }
}

/// <summary>
/// Template usage statistics
/// </summary>
public class TemplateUsageStatisticsDto
{
    public Guid TemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public int TotalUsage { get; set; }
    public int SuccessfulDeliveries { get; set; }
    public int FailedDeliveries { get; set; }
    public double SuccessRate { get; set; }
    public DateTime? LastUsed { get; set; }
    public Dictionary<NotificationStatus, int> UsageByStatus { get; set; } = new();
    public Dictionary<string, int> UsageByProvider { get; set; } = new();
    public List<DailyUsageDto> DailyUsage { get; set; } = new();
}

/// <summary>
/// Daily usage statistics
/// </summary>
public class DailyUsageDto
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
    public int Successful { get; set; }
    public int Failed { get; set; }
}