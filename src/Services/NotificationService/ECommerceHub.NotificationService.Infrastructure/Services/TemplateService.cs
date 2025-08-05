using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.NotificationService.Infrastructure.Services;

/// <summary>
/// Implementation of template service for managing notification templates
/// </summary>
public class TemplateService : ITemplateService
{
    private readonly ITemplateEngine _templateEngine;
    private readonly ILogger<TemplateService> _logger;
    
    // In-memory storage for demo purposes
    private readonly Dictionary<Guid, TemplateResponseDto> _templates = new();

    public TemplateService(ITemplateEngine templateEngine, ILogger<TemplateService> logger)
    {
        _templateEngine = templateEngine;
        _logger = logger;
        
        InitializeDefaultTemplates();
    }

    public async Task<TemplateResponseDto> CreateTemplateAsync(CreateTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating template: {Name}", request.Name);

        var templateId = Guid.NewGuid();
        var template = new TemplateResponseDto
        {
            Id = templateId,
            Name = request.Name,
            Description = request.Description,
            Subject = request.Subject,
            Body = request.Body,
            HtmlBody = request.HtmlBody,
            TemplateType = request.TemplateType,
            Parameters = request.Parameters,
            DefaultSender = request.DefaultSender,
            Category = request.Category,
            Language = request.Language,
            ProviderConfig = request.ProviderConfig,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Version = 1
        };

        _templates[templateId] = template;

        return template;
    }

    public async Task<TemplateResponseDto> UpdateTemplateAsync(Guid templateId, UpdateTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating template {TemplateId}", templateId);

        if (!_templates.TryGetValue(templateId, out var template))
        {
            throw new KeyNotFoundException($"Template {templateId} not found");
        }

        template.Name = request.Name;
        template.Description = request.Description;
        template.Subject = request.Subject;
        template.Body = request.Body;
        template.HtmlBody = request.HtmlBody;
        template.Parameters = request.Parameters;
        template.DefaultSender = request.DefaultSender;
        template.Category = request.Category;
        template.ProviderConfig = request.ProviderConfig;

        template.UpdatedAt = DateTime.UtcNow;
        template.Version++;

        _templates[templateId] = template;

        return template;
    }

    public async Task<TemplateResponseDto?> GetTemplateAsync(Guid templateId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting template {TemplateId}", templateId);

        return _templates.TryGetValue(templateId, out var template) ? template : null;
    }

    public async Task<List<TemplateResponseDto>> GetTemplatesAsync(NotificationTemplateType? templateType = null, string? category = null, bool? isActive = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting templates with filters - Type: {TemplateType}, Category: {Category}, Active: {IsActive}", 
            templateType, category, isActive);

        var query = _templates.Values.AsEnumerable();

        if (templateType.HasValue)
            query = query.Where(t => t.TemplateType == templateType.Value);

        if (!string.IsNullOrEmpty(category))
            query = query.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

        if (isActive.HasValue)
            query = query.Where(t => t.IsActive == isActive.Value);

        return query.OrderBy(t => t.Name).ToList();
    }

    public async Task<bool> DeleteTemplateAsync(Guid templateId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting template {TemplateId}", templateId);

        return _templates.Remove(templateId);
    }

    public async Task<bool> ActivateTemplateAsync(Guid templateId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Activating template {TemplateId}", templateId);

        if (_templates.TryGetValue(templateId, out var template))
        {
            template.IsActive = true;
            template.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        return false;
    }

    public async Task<bool> DeactivateTemplateAsync(Guid templateId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deactivating template {TemplateId}", templateId);

        if (_templates.TryGetValue(templateId, out var template))
        {
            template.IsActive = false;
            template.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        return false;
    }

    public async Task<TemplatePreviewDto> PreviewTemplateAsync(Guid templateId, Dictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Previewing template {TemplateId}", templateId);

        if (!_templates.TryGetValue(templateId, out var template))
        {
            throw new KeyNotFoundException($"Template {templateId} not found");
        }

        try
        {
            // Convert string dictionary to object dictionary for template engine
            var objectParameters = parameters.ToDictionary(kvp => kvp.Key, kvp => (object)kvp.Value);

            var subjectResult = await _templateEngine.ProcessAsync(template.Subject, objectParameters, cancellationToken);
            var bodyResult = await _templateEngine.ProcessAsync(template.Body, objectParameters, cancellationToken);
            
            string? processedHtmlBody = null;
            var validationErrors = new List<string>();
            var missingParameters = new List<string>();
            var unusedParameters = new List<string>();

            if (!string.IsNullOrEmpty(template.HtmlBody))
            {
                var htmlResult = await _templateEngine.ProcessAsync(template.HtmlBody, objectParameters, cancellationToken);
                processedHtmlBody = htmlResult.ProcessedContent;
                if (!htmlResult.IsSuccess)
                {
                    validationErrors.AddRange(htmlResult.Errors);
                }
                missingParameters.AddRange(htmlResult.MissingParameters);
            }

            if (!subjectResult.IsSuccess)
            {
                validationErrors.AddRange(subjectResult.Errors);
            }
            
            if (!bodyResult.IsSuccess)
            {
                validationErrors.AddRange(bodyResult.Errors);
            }

            missingParameters.AddRange(subjectResult.MissingParameters);
            missingParameters.AddRange(bodyResult.MissingParameters);

            // Find unused parameters
            var allUsedParams = new HashSet<string>();
            if (subjectResult.Metadata?.ContainsKey("usedParameters") == true)
            {
                var usedParams = subjectResult.Metadata["usedParameters"] as List<string> ?? new List<string>();
                foreach (var param in usedParams) allUsedParams.Add(param);
            }
            if (bodyResult.Metadata?.ContainsKey("usedParameters") == true)
            {
                var usedParams = bodyResult.Metadata["usedParameters"] as List<string> ?? new List<string>();
                foreach (var param in usedParams) allUsedParams.Add(param);
            }

            unusedParameters = parameters.Keys.Except(allUsedParams).ToList();

            return new TemplatePreviewDto
            {
                ProcessedSubject = subjectResult.ProcessedContent ?? string.Empty,
                ProcessedBody = bodyResult.ProcessedContent ?? string.Empty,
                ProcessedHtmlBody = processedHtmlBody,
                MissingParameters = missingParameters.Distinct().ToList(),
                UnusedParameters = unusedParameters,
                IsValid = validationErrors.Count == 0,
                ValidationErrors = validationErrors
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error previewing template {TemplateId}: {Error}", templateId, ex.Message);
            throw;
        }
    }

    public async Task<TemplateValidationDto> ValidateTemplateAsync(string subject, string body, string? htmlBody = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Validating template");

        var errors = new List<TemplateValidationErrorDto>();
        var extractedParameters = new HashSet<string>();

        try
        {
            // Basic validation
            if (string.IsNullOrWhiteSpace(subject))
            {
                errors.Add(new TemplateValidationErrorDto
                {
                    Field = "Subject",
                    Message = "Subject is required"
                });
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                errors.Add(new TemplateValidationErrorDto
                {
                    Field = "Body",
                    Message = "Body is required"
                });
            }

            // Validate templates using the template engine
            if (!string.IsNullOrWhiteSpace(subject))
            {
                var subjectValidation = await _templateEngine.ValidateAsync(subject, cancellationToken);
                if (!subjectValidation.IsValid)
                {
                    foreach (var error in subjectValidation.Errors)
                    {
                        errors.Add(new TemplateValidationErrorDto
                        {
                            Field = "Subject",
                            Message = error
                        });
                    }
                }
                else
                {
                    foreach (var param in subjectValidation.ExtractedParameters)
                    {
                        extractedParameters.Add(param);
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(body))
            {
                var bodyValidation = await _templateEngine.ValidateAsync(body, cancellationToken);
                if (!bodyValidation.IsValid)
                {
                    foreach (var error in bodyValidation.Errors)
                    {
                        errors.Add(new TemplateValidationErrorDto
                        {
                            Field = "Body",
                            Message = error
                        });
                    }
                }
                else
                {
                    foreach (var param in bodyValidation.ExtractedParameters)
                    {
                        extractedParameters.Add(param);
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(htmlBody))
            {
                var htmlValidation = await _templateEngine.ValidateAsync(htmlBody, cancellationToken);
                if (!htmlValidation.IsValid)
                {
                    foreach (var error in htmlValidation.Errors)
                    {
                        errors.Add(new TemplateValidationErrorDto
                        {
                            Field = "HtmlBody",
                            Message = error
                        });
                    }
                }
                else
                {
                    foreach (var param in htmlValidation.ExtractedParameters)
                    {
                        extractedParameters.Add(param);
                    }
                }
            }

            return new TemplateValidationDto
            {
                IsValid = errors.Count == 0,
                Errors = errors,
                ExtractedParameters = extractedParameters.ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating template: {Error}", ex.Message);
            
            return new TemplateValidationDto
            {
                IsValid = false,
                Errors = new List<TemplateValidationErrorDto>
                {
                    new TemplateValidationErrorDto
                    {
                        Field = "General",
                        Message = $"Validation error: {ex.Message}"
                    }
                },
                ExtractedParameters = new List<string>()
            };
        }
    }

    public async Task<TemplateResponseDto> CreateTemplateVersionAsync(Guid templateId, CreateTemplateVersionRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new version for template {TemplateId}", templateId);

        if (!_templates.TryGetValue(templateId, out var existingTemplate))
        {
            throw new KeyNotFoundException($"Template {templateId} not found");
        }

        var newVersionId = Guid.NewGuid();
        var newVersion = new TemplateResponseDto
        {
            Id = newVersionId,
            Name = existingTemplate.Name,
            Description = existingTemplate.Description,
            Subject = request.Subject,
            Body = request.Body,
            HtmlBody = request.HtmlBody,
            Parameters = request.Parameters,
            TemplateType = existingTemplate.TemplateType,
            DefaultSender = existingTemplate.DefaultSender,
            Category = existingTemplate.Category,
            Language = existingTemplate.Language,
            ProviderConfig = existingTemplate.ProviderConfig,
            IsActive = false, // New versions start as inactive
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Version = existingTemplate.Version + 1
        };

        _templates[newVersionId] = newVersion;

        return newVersion;
    }

    public async Task<TemplateUsageStatisticsDto> GetTemplateUsageStatisticsAsync(Guid templateId, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting usage statistics for template {TemplateId}", templateId);

        if (!_templates.TryGetValue(templateId, out var template))
        {
            throw new KeyNotFoundException($"Template {templateId} not found");
        }

        var from = fromDate ?? DateTime.UtcNow.AddDays(-30);
        var to = toDate ?? DateTime.UtcNow;

        // For demo purposes, return mock statistics
        return new TemplateUsageStatisticsDto
        {
            TemplateId = templateId,
            TemplateName = template.Name,
            TotalUsage = 100,
            SuccessfulDeliveries = 95,
            FailedDeliveries = 5,
            SuccessRate = 95.0,
            LastUsed = DateTime.UtcNow.AddHours(-2),
            UsageByStatus = new Dictionary<NotificationStatus, int>
            {
                { NotificationStatus.Sent, 95 },
                { NotificationStatus.Failed, 5 }
            },
            UsageByProvider = new Dictionary<string, int>
            {
                { "SendGrid", 70 },
                { "Twilio", 20 },
                { "FCM", 10 }
            },
            DailyUsage = GenerateMockDailyUsage(from, to)
        };
    }

    private List<DailyUsageDto> GenerateMockDailyUsage(DateTime fromDate, DateTime toDate)
    {
        var dailyUsage = new List<DailyUsageDto>();
        var random = new Random();

        for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
        {
            var total = random.Next(0, 10);
            var successful = (int)(total * 0.95);
            var failed = total - successful;

            dailyUsage.Add(new DailyUsageDto
            {
                Date = date,
                Count = total,
                Successful = successful,
                Failed = failed
            });
        }

        return dailyUsage;
    }

    private void InitializeDefaultTemplates()
    {
        var templates = new[]
        {
            new TemplateResponseDto
            {
                Id = Guid.NewGuid(),
                Name = "Order Confirmation Email",
                Description = "Email template for order confirmations",
                Subject = "Order Confirmation - #{{OrderId}}",
                Body = "Hello {{CustomerName}},\n\nThank you for your order! Your order #{{OrderId}} has been confirmed and is being processed.\n\nOrder Total: ${{TotalAmount}}\n\nWe'll send you another email when your order ships.\n\nThank you for shopping with us!",
                Parameters = new List<string> { "CustomerName", "OrderId", "TotalAmount" },
                TemplateType = NotificationTemplateType.Email,
                DefaultSender = "orders@ecommercehub.com",
                Category = "order_updates",
                Language = "en",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                UpdatedAt = DateTime.UtcNow.AddDays(-10),
                Version = 1
            },
            new TemplateResponseDto
            {
                Id = Guid.NewGuid(),
                Name = "Order Confirmation SMS",
                Description = "SMS template for order confirmations",
                Subject = "Order Confirmed",
                Body = "Hi {{CustomerName}}! Your order #{{OrderId}} for ${{TotalAmount}} has been confirmed. Track your order at our website.",
                Parameters = new List<string> { "CustomerName", "OrderId", "TotalAmount" },
                TemplateType = NotificationTemplateType.SMS,
                Category = "order_updates",
                Language = "en",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                UpdatedAt = DateTime.UtcNow.AddDays(-10),
                Version = 1
            },
            new TemplateResponseDto
            {
                Id = Guid.NewGuid(),
                Name = "Order Status Update",
                Description = "Email template for order status updates",
                Subject = "Order Status Update - #{{OrderId}}",
                Body = "Hello {{CustomerName}},\n\nYour order #{{OrderId}} status has been updated to: {{NewStatus}}\n\n{{#if TrackingNumber}}Tracking Number: {{TrackingNumber}}{{/if}}\n\nThank you for your business!",
                Parameters = new List<string> { "CustomerName", "OrderId", "NewStatus", "TrackingNumber" },
                TemplateType = NotificationTemplateType.Email,
                DefaultSender = "orders@ecommercehub.com",
                Category = "order_updates",
                Language = "en",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-8),
                UpdatedAt = DateTime.UtcNow.AddDays(-8),
                Version = 1
            }
        };

        foreach (var template in templates)
        {
            _templates[template.Id] = template;
        }

        _logger.LogInformation("Initialized {Count} default templates", templates.Length);
    }
}