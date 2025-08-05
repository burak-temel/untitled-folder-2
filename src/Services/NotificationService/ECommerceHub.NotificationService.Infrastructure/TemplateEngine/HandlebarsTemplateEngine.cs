using ECommerceHub.NotificationService.Application.Interfaces;
using HandlebarsDotNet;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ECommerceHub.NotificationService.Infrastructure.TemplateEngine;

/// <summary>
/// Handlebars.NET-based template engine implementation
/// </summary>
public class HandlebarsTemplateEngine : ITemplateEngine
{
    private readonly IHandlebars _handlebars;
    private readonly ILogger<HandlebarsTemplateEngine> _logger;
    private readonly ConcurrentDictionary<string, CompiledTemplate> _compiledTemplates;

    public HandlebarsTemplateEngine(ILogger<HandlebarsTemplateEngine> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _compiledTemplates = new ConcurrentDictionary<string, CompiledTemplate>();
        
        // Create Handlebars instance with custom configuration
        _handlebars = Handlebars.Create(new HandlebarsConfiguration
        {
            ThrowOnUnresolvedBindingExpression = false,
            UnresolvedBindingFormatter = "{{{0}}}" // Show unresolved bindings in output for debugging
        });

        RegisterBuiltInHelpers();
    }

    public async Task<TemplateProcessingResult> ProcessAsync(string template, Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var compiledTemplate = await CompileAsync(template, cancellationToken);
            var result = await compiledTemplate.ProcessAsync(parameters, cancellationToken);
            
            stopwatch.Stop();
            result.ProcessingTime = stopwatch.Elapsed;
            
            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error processing template");
            
            return TemplateProcessingResult.Failure(
                new List<string> { ex.Message },
                stopwatch.Elapsed);
        }
    }

    public async Task<TemplateValidationResult> ValidateAsync(string template, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Make async for consistency
        
        try
        {
            // Try to compile the template to validate syntax
            var compiledTemplate = _handlebars.Compile(template);
            
            // Extract parameters from the template
            var parameters = await ExtractParametersAsync(template, cancellationToken);
            
            return TemplateValidationResult.Valid(parameters, new Dictionary<string, object>
            {
                ["engine"] = "Handlebars",
                ["template_length"] = template.Length
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Template validation failed");
            
            return TemplateValidationResult.Invalid(new List<string> { ex.Message });
        }
    }

    public async Task<List<string>> ExtractParametersAsync(string template, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Make async for consistency
        
        var parameters = new HashSet<string>();
        
        try
        {
            // Regex pattern to match Handlebars expressions
            // Matches {{variable}}, {{{variable}}}, {{#if variable}}, {{variable.property}}, etc.
            var pattern = @"\{\{(?:#|/)?(?:\s*)?([a-zA-Z_][a-zA-Z0-9_.]*)(?:\s*)?\}?\}";
            var matches = Regex.Matches(template, pattern, RegexOptions.IgnoreCase);
            
            foreach (Match match in matches)
            {
                if (match.Groups.Count > 1)
                {
                    var paramName = match.Groups[1].Value.Trim();
                    
                    // Skip Handlebars built-in helpers and keywords
                    if (!IsHandlebarsKeyword(paramName))
                    {
                        // Extract the root parameter name (before any dots)
                        var rootParam = paramName.Split('.')[0];
                        parameters.Add(rootParam);
                    }
                }
            }
            
            return parameters.ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting parameters from template");
            return new List<string>();
        }
    }

    public async Task<ICompiledTemplate> CompileAsync(string template, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Make async for consistency
        
        var templateHash = ComputeHash(template);
        
        return _compiledTemplates.GetOrAdd(templateHash, _ =>
        {
            try
            {
                var compiledHandlebarsTemplate = _handlebars.Compile(template);
                return new CompiledTemplate(templateHash, template, compiledHandlebarsTemplate, _logger);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error compiling template");
                throw;
            }
        });
    }

    public void RegisterHelper(string name, Func<object[], object> helper)
    {
        _handlebars.RegisterHelper(name, (writer, context, parameters) =>
        {
            try
            {
                var paramArray = parameters.Select(p => p).ToArray();
                var result = helper(paramArray);
                writer.WriteSafeString(result?.ToString() ?? string.Empty);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing helper {HelperName}", name);
                writer.WriteSafeString($"[Helper Error: {name}]");
            }
        });
    }

    public TemplateEngineInfo GetEngineInfo()
    {
        return new TemplateEngineInfo
        {
            Name = "Handlebars.NET",
            Version = typeof(IHandlebars).Assembly.GetName().Version?.ToString() ?? "Unknown",
            SupportedFeatures = new List<string>
            {
                "conditionals",
                "loops",
                "partials",
                "helpers",
                "block_helpers",
                "nested_properties",
                "html_escaping",
                "raw_output"
            },
            SyntaxExamples = new Dictionary<string, string>
            {
                ["Variable"] = "{{name}}",
                ["Raw HTML"] = "{{{html_content}}}",
                ["Conditional"] = "{{#if condition}}Yes{{else}}No{{/if}}",
                ["Loop"] = "{{#each items}}{{this}}{{/each}}",
                ["Nested Property"] = "{{user.profile.name}}",
                ["Helper"] = "{{formatDate date 'yyyy-MM-dd'}}",
                ["With Context"] = "{{#with user}}{{name}} - {{email}}{{/with}}"
            }
        };
    }

    private void RegisterBuiltInHelpers()
    {
        // Date formatting helper
        RegisterHelper("formatDate", parameters =>
        {
            if (parameters.Length < 1) return string.Empty;
            
            var dateValue = parameters[0];
            var format = parameters.Length > 1 ? parameters[1]?.ToString() : "yyyy-MM-dd";
            
            if (DateTime.TryParse(dateValue?.ToString(), out var date))
            {
                return date.ToString(format);
            }
            
            return dateValue?.ToString() ?? string.Empty;
        });

        // Number formatting helper
        RegisterHelper("formatNumber", parameters =>
        {
            if (parameters.Length < 1) return string.Empty;
            
            var numberValue = parameters[0];
            var format = parameters.Length > 1 ? parameters[1]?.ToString() : "N2";
            
            if (decimal.TryParse(numberValue?.ToString(), out var number))
            {
                return number.ToString(format);
            }
            
            return numberValue?.ToString() ?? string.Empty;
        });

        // Currency formatting helper
        RegisterHelper("formatCurrency", parameters =>
        {
            if (parameters.Length < 1) return string.Empty;
            
            var amountValue = parameters[0];
            var currencyCode = parameters.Length > 1 ? parameters[1]?.ToString() : "USD";
            
            if (decimal.TryParse(amountValue?.ToString(), out var amount))
            {
                return $"{currencyCode} {amount:N2}";
            }
            
            return amountValue?.ToString() ?? string.Empty;
        });

        // String manipulation helpers
        RegisterHelper("upper", parameters =>
        {
            return parameters.Length > 0 ? parameters[0]?.ToString()?.ToUpperInvariant() ?? string.Empty : string.Empty;
        });

        RegisterHelper("lower", parameters =>
        {
            return parameters.Length > 0 ? parameters[0]?.ToString()?.ToLowerInvariant() ?? string.Empty : string.Empty;
        });

        RegisterHelper("capitalize", parameters =>
        {
            var input = parameters.Length > 0 ? parameters[0]?.ToString() : string.Empty;
            return string.IsNullOrEmpty(input) ? string.Empty : 
                char.ToUpperInvariant(input[0]) + input[1..].ToLowerInvariant();
        });

        // URL encoding helper
        RegisterHelper("urlEncode", parameters =>
        {
            return parameters.Length > 0 ? Uri.EscapeDataString(parameters[0]?.ToString() ?? string.Empty) : string.Empty;
        });

        // Default value helper
        RegisterHelper("default", parameters =>
        {
            if (parameters.Length < 2) return string.Empty;
            
            var value = parameters[0]?.ToString();
            var defaultValue = parameters[1]?.ToString() ?? string.Empty;
            
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        });
    }

    private static bool IsHandlebarsKeyword(string paramName)
    {
        var keywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "if", "unless", "each", "with", "else", "this", "true", "false", "null",
            "lookup", "log", "blockHelperMissing", "helperMissing"
        };
        
        return keywords.Contains(paramName);
    }

    private static string ComputeHash(string input)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hashBytes)[..16]; // Use first 16 characters for cache key
    }
}

/// <summary>
/// Compiled Handlebars template implementation
/// </summary>
internal class CompiledTemplate : ICompiledTemplate
{
    private readonly HandlebarsTemplate<object, object> _compiledTemplate;
    private readonly ILogger _logger;

    public string Id { get; }
    public string Template { get; }
    public DateTime CompiledAt { get; }

    public CompiledTemplate(string id, string template, HandlebarsTemplate<object, object> compiledTemplate, ILogger logger)
    {
        Id = id;
        Template = template;
        _compiledTemplate = compiledTemplate;
        _logger = logger;
        CompiledAt = DateTime.UtcNow;
    }

    public async Task<TemplateProcessingResult> ProcessAsync(Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // Make async for consistency
        
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var processedContent = _compiledTemplate(parameters);
            stopwatch.Stop();
            
            // Check for unresolved bindings
            var missingParameters = ExtractMissingParameters(processedContent);
            
            return TemplateProcessingResult.Success(
                processedContent,
                stopwatch.Elapsed,
                new Dictionary<string, object>
                {
                    ["template_id"] = Id,
                    ["parameter_count"] = parameters.Count,
                    ["missing_parameters"] = missingParameters
                });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error processing compiled template {TemplateId}", Id);
            
            return TemplateProcessingResult.Failure(
                new List<string> { ex.Message },
                stopwatch.Elapsed);
        }
    }

    private static List<string> ExtractMissingParameters(string processedContent)
    {
        var missingParams = new List<string>();
        
        // Look for unresolved Handlebars expressions in the output
        var pattern = @"\{\{([^}]+)\}\}";
        var matches = Regex.Matches(processedContent, pattern);
        
        foreach (Match match in matches)
        {
            if (match.Groups.Count > 1)
            {
                missingParams.Add(match.Groups[1].Value.Trim());
            }
        }
        
        return missingParams.Distinct().ToList();
    }
}