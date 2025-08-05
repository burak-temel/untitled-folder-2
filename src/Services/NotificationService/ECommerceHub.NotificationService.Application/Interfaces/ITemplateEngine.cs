namespace ECommerceHub.NotificationService.Application.Interfaces;

/// <summary>
/// Interface for template processing engines
/// </summary>
public interface ITemplateEngine
{
    /// <summary>
    /// Processes a template with the provided parameters
    /// </summary>
    Task<TemplateProcessingResult> ProcessAsync(string template, Dictionary<string, object> parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates template syntax
    /// </summary>
    Task<TemplateValidationResult> ValidateAsync(string template, CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts parameter names from a template
    /// </summary>
    Task<List<string>> ExtractParametersAsync(string template, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compiles a template for better performance with repeated use
    /// </summary>
    Task<ICompiledTemplate> CompileAsync(string template, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a custom helper function
    /// </summary>
    void RegisterHelper(string name, Func<object[], object> helper);

    /// <summary>
    /// Gets information about the template engine
    /// </summary>
    TemplateEngineInfo GetEngineInfo();
}

/// <summary>
/// Compiled template for efficient repeated processing
/// </summary>
public interface ICompiledTemplate
{
    /// <summary>
    /// Template identifier
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Original template content
    /// </summary>
    string Template { get; }

    /// <summary>
    /// When the template was compiled
    /// </summary>
    DateTime CompiledAt { get; }

    /// <summary>
    /// Processes the compiled template with parameters
    /// </summary>
    Task<TemplateProcessingResult> ProcessAsync(Dictionary<string, object> parameters, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of template processing
/// </summary>
public class TemplateProcessingResult
{
    public bool IsSuccess { get; set; }
    public string? ProcessedContent { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> MissingParameters { get; set; } = new();
    public TimeSpan ProcessingTime { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }

    public static TemplateProcessingResult Success(string processedContent, TimeSpan processingTime, Dictionary<string, object>? metadata = null)
    {
        return new TemplateProcessingResult
        {
            IsSuccess = true,
            ProcessedContent = processedContent,
            ProcessingTime = processingTime,
            Metadata = metadata
        };
    }

    public static TemplateProcessingResult Failure(List<string> errors, TimeSpan processingTime)
    {
        return new TemplateProcessingResult
        {
            IsSuccess = false,
            Errors = errors,
            ProcessingTime = processingTime
        };
    }
}

/// <summary>
/// Result of template validation
/// </summary>
public class TemplateValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<string> ExtractedParameters { get; set; } = new();
    public Dictionary<string, object>? Metadata { get; set; }

    public static TemplateValidationResult Valid(List<string> parameters, Dictionary<string, object>? metadata = null)
    {
        return new TemplateValidationResult
        {
            IsValid = true,
            ExtractedParameters = parameters,
            Metadata = metadata
        };
    }

    public static TemplateValidationResult Invalid(List<string> errors, List<string>? warnings = null)
    {
        return new TemplateValidationResult
        {
            IsValid = false,
            Errors = errors,
            Warnings = warnings ?? new List<string>()
        };
    }
}

/// <summary>
/// Information about the template engine
/// </summary>
public class TemplateEngineInfo
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public List<string> SupportedFeatures { get; set; } = new();
    public Dictionary<string, string> SyntaxExamples { get; set; } = new();
}