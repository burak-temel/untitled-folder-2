using System.Security.Cryptography;
using System.Text;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Monitoring;

/// <summary>
/// Interface for generating correlation IDs
/// </summary>
public interface ICorrelationIdGenerator
{
    /// <summary>
    /// Generates a new correlation ID
    /// </summary>
    string GenerateCorrelationId();

    /// <summary>
    /// Generates a correlation ID with a specific prefix
    /// </summary>
    string GenerateCorrelationId(string prefix);

    /// <summary>
    /// Validates if a string is a valid correlation ID format
    /// </summary>
    bool IsValidCorrelationId(string correlationId);
}

/// <summary>
/// Correlation ID generator implementation
/// </summary>
public class CorrelationIdGenerator : ICorrelationIdGenerator
{
    private static readonly Random _random = new();
    
    public string GenerateCorrelationId()
    {
        // Generate a correlation ID in format: timestamp-random-guid
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var randomPart = GenerateRandomString(6);
        var guidPart = Guid.NewGuid().ToString("N")[..8]; // First 8 characters of GUID
        
        return $"{timestamp:x}-{randomPart}-{guidPart}";
    }

    public string GenerateCorrelationId(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return GenerateCorrelationId();
        }
        
        // Sanitize prefix
        var sanitizedPrefix = SanitizePrefix(prefix);
        var baseId = GenerateCorrelationId();
        
        return $"{sanitizedPrefix}-{baseId}";
    }

    public bool IsValidCorrelationId(string correlationId)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return false;
        }

        // Check length constraints
        if (correlationId.Length < 10 || correlationId.Length > 100)
        {
            return false;
        }

        // Check for valid characters (alphanumeric, hyphens, underscores)
        return correlationId.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_');
    }

    private string GenerateRandomString(int length)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
        var result = new StringBuilder(length);
        
        for (int i = 0; i < length; i++)
        {
            result.Append(chars[_random.Next(chars.Length)]);
        }
        
        return result.ToString();
    }

    private string SanitizePrefix(string prefix)
    {
        // Remove invalid characters and limit length
        var sanitized = new StringBuilder();
        
        foreach (char c in prefix.Take(20)) // Limit prefix to 20 characters
        {
            if (char.IsLetterOrDigit(c) || c == '_')
            {
                sanitized.Append(char.ToLower(c));
            }
            else if (c == ' ' || c == '-')
            {
                sanitized.Append('_');
            }
        }
        
        return sanitized.ToString().Trim('_');
    }
}

/// <summary>
/// Static helper for correlation context management
/// </summary>
public static class CorrelationContext
{
    private static readonly AsyncLocal<string?> _correlationId = new();

    /// <summary>
    /// Gets the current correlation ID
    /// </summary>
    public static string? Current => _correlationId.Value;

    /// <summary>
    /// Sets the current correlation ID
    /// </summary>
    public static void Set(string correlationId)
    {
        _correlationId.Value = correlationId;
    }

    /// <summary>
    /// Clears the current correlation ID
    /// </summary>
    public static void Clear()
    {
        _correlationId.Value = null;
    }

    /// <summary>
    /// Executes an action with a specific correlation ID
    /// </summary>
    public static async Task ExecuteWithCorrelationIdAsync(string correlationId, Func<Task> action)
    {
        var previousId = _correlationId.Value;
        _correlationId.Value = correlationId;
        
        try
        {
            await action();
        }
        finally
        {
            _correlationId.Value = previousId;
        }
    }

    /// <summary>
    /// Executes a function with a specific correlation ID
    /// </summary>
    public static async Task<T> ExecuteWithCorrelationIdAsync<T>(string correlationId, Func<Task<T>> function)
    {
        var previousId = _correlationId.Value;
        _correlationId.Value = correlationId;
        
        try
        {
            return await function();
        }
        finally
        {
            _correlationId.Value = previousId;
        }
    }
}