using System.Diagnostics;
using System.Text;

namespace ECommerceHub.OrderService.API.Middleware;

/// <summary>
/// Middleware for logging HTTP requests and responses
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrCreateCorrelationId(context);
        var stopwatch = Stopwatch.StartNew();

        // Log request
        await LogRequestAsync(context, correlationId);

        // Capture the original response body stream
        var originalResponseBodyStream = context.Response.Body;

        try
        {
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            // Call the next middleware
            await _next(context);

            stopwatch.Stop();

            // Log response
            await LogResponseAsync(context, correlationId, stopwatch.ElapsedMilliseconds);

            // Copy the response back to the original stream
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
        }
        finally
        {
            context.Response.Body = originalResponseBodyStream;
        }
    }

    private static string GetOrCreateCorrelationId(HttpContext context)
    {
        const string correlationIdHeader = "X-Correlation-ID";
        
        if (context.Request.Headers.TryGetValue(correlationIdHeader, out var correlationId))
        {
            var id = correlationId.FirstOrDefault();
            if (!string.IsNullOrEmpty(id))
            {
                context.Response.Headers[correlationIdHeader] = id;
                return id;
            }
        }

        var newCorrelationId = Guid.NewGuid().ToString();
        context.Response.Headers[correlationIdHeader] = newCorrelationId;
        return newCorrelationId;
    }

    private async Task LogRequestAsync(HttpContext context, string correlationId)
    {
        try
        {
            var request = context.Request;
            var requestInfo = new
            {
                CorrelationId = correlationId,
                Method = request.Method,
                Path = request.Path.Value,
                QueryString = request.QueryString.Value,
                UserAgent = request.Headers["User-Agent"].FirstOrDefault(),
                RemoteIP = GetClientIpAddress(context),
                Headers = GetSafeHeaders(request.Headers)
            };

            _logger.LogInformation("HTTP Request: {RequestInfo}", requestInfo);

            // Log request body for POST/PUT requests (excluding binary content)
            if (ShouldLogRequestBody(request))
            {
                var body = await GetRequestBodyAsync(request);
                if (!string.IsNullOrEmpty(body))
                {
                    _logger.LogInformation("Request Body: {RequestBody}", body);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to log request for correlation ID {CorrelationId}", correlationId);
        }
    }

    private async Task LogResponseAsync(HttpContext context, string correlationId, long elapsedMilliseconds)
    {
        try
        {
            var response = context.Response;
            var responseInfo = new
            {
                CorrelationId = correlationId,
                StatusCode = response.StatusCode,
                ElapsedMs = elapsedMilliseconds,
                ContentType = response.ContentType,
                ContentLength = response.ContentLength
            };

            var logLevel = response.StatusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
            _logger.Log(logLevel, "HTTP Response: {ResponseInfo}", responseInfo);

            // Log response body for error responses
            if (response.StatusCode >= 400 && ShouldLogResponseBody(response))
            {
                var body = await GetResponseBodyAsync(response);
                if (!string.IsNullOrEmpty(body))
                {
                    _logger.LogWarning("Error Response Body: {ResponseBody}", body);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to log response for correlation ID {CorrelationId}", correlationId);
        }
    }

    private static string GetClientIpAddress(HttpContext context)
    {
        // Check for X-Forwarded-For header (load balancers/proxies)
        var xForwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(xForwardedFor))
        {
            return xForwardedFor.Split(',')[0].Trim();
        }

        // Check for X-Real-IP header
        var xRealIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(xRealIp))
        {
            return xRealIp;
        }

        // Fallback to remote IP address
        return context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
    }

    private static Dictionary<string, string> GetSafeHeaders(IHeaderDictionary headers)
    {
        var sensitiveHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Authorization", "Cookie", "Set-Cookie", "X-API-Key", "X-Auth-Token"
        };

        return headers
            .Where(h => !sensitiveHeaders.Contains(h.Key))
            .ToDictionary(h => h.Key, h => string.Join(", ", h.Value), StringComparer.OrdinalIgnoreCase);
    }

    private static bool ShouldLogRequestBody(HttpRequest request)
    {
        if (request.ContentLength == null || request.ContentLength == 0)
            return false;

        if (request.ContentLength > 10 * 1024) // Don't log bodies larger than 10KB
            return false;

        var contentType = request.ContentType?.ToLowerInvariant() ?? "";
        
        // Only log text-based content types
        return contentType.Contains("application/json") ||
               contentType.Contains("application/xml") ||
               contentType.Contains("text/") ||
               contentType.Contains("application/x-www-form-urlencoded");
    }

    private static bool ShouldLogResponseBody(HttpResponse response)
    {
        if (response.ContentLength == null || response.ContentLength == 0)
            return false;

        if (response.ContentLength > 10 * 1024) // Don't log bodies larger than 10KB
            return false;

        var contentType = response.ContentType?.ToLowerInvariant() ?? "";
        
        // Only log text-based content types
        return contentType.Contains("application/json") ||
               contentType.Contains("application/xml") ||
               contentType.Contains("text/");
    }

    private static async Task<string> GetRequestBodyAsync(HttpRequest request)
    {
        try
        {
            request.EnableBuffering();
            request.Body.Position = 0;

            using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            request.Body.Position = 0;

            return body;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static async Task<string> GetResponseBodyAsync(HttpResponse response)
    {
        try
        {
            response.Body.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(response.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            response.Body.Seek(0, SeekOrigin.Begin);

            return body;
        }
        catch
        {
            return string.Empty;
        }
    }
}