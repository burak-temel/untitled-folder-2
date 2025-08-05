using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Service for managing notification templates
/// </summary>
public interface ITemplateService
{
    /// <summary>
    /// Creates a new notification template
    /// </summary>
    Task<TemplateResponseDto> CreateTemplateAsync(CreateTemplateRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing template
    /// </summary>
    Task<TemplateResponseDto> UpdateTemplateAsync(Guid templateId, UpdateTemplateRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a template by ID
    /// </summary>
    Task<TemplateResponseDto?> GetTemplateAsync(Guid templateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all templates with optional filtering
    /// </summary>
    Task<List<TemplateResponseDto>> GetTemplatesAsync(NotificationTemplateType? templateType = null, string? category = null, bool? isActive = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a template
    /// </summary>
    Task<bool> DeleteTemplateAsync(Guid templateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activates a template
    /// </summary>
    Task<bool> ActivateTemplateAsync(Guid templateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deactivates a template
    /// </summary>
    Task<bool> DeactivateTemplateAsync(Guid templateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Previews a template with sample data
    /// </summary>
    Task<TemplatePreviewDto> PreviewTemplateAsync(Guid templateId, Dictionary<string, string> parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates template syntax
    /// </summary>
    Task<TemplateValidationDto> ValidateTemplateAsync(string subject, string body, string? htmlBody = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new version of an existing template
    /// </summary>
    Task<TemplateResponseDto> CreateTemplateVersionAsync(Guid templateId, CreateTemplateVersionRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets template usage statistics
    /// </summary>
    Task<TemplateUsageStatisticsDto> GetTemplateUsageStatisticsAsync(Guid templateId, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);
}