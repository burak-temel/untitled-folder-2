using System.Diagnostics;

namespace ECommerceHub.OrderService.API.Middleware;

/// <summary>
/// Middleware for monitoring performance and detecting slow requests
/// </summary>
public class PerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceMiddleware> _logger;
    private readonly long _slowRequestThresholdMs;

    public PerformanceMiddleware(RequestDelegate next, ILogger<PerformanceMiddleware> logger, IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _slowRequestThresholdMs = configuration.GetValue<long>("Performance:SlowRequestThresholdMs", 1000);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = context.TraceIdentifier;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            
            var elapsedMs = stopwatch.ElapsedMilliseconds;
            var request = context.Request;
            var response = context.Response;

            // Add performance headers
            context.Response.Headers.TryAdd("X-Response-Time-Ms", elapsedMs.ToString());

            // Log performance metrics
            var performanceData = new
            {
                RequestId = requestId,
                Method = request.Method,
                Path = request.Path.Value,
                StatusCode = response.StatusCode,
                ElapsedMs = elapsedMs,
                IsSlowRequest = elapsedMs > _slowRequestThresholdMs
            };

            if (elapsedMs > _slowRequestThresholdMs)
            {
                _logger.LogWarning("Slow request detected: {PerformanceData}", performanceData);
            }
            else
            {
                _logger.LogDebug("Request completed: {PerformanceData}", performanceData);
            }

            // Log additional metrics for specific endpoints
            if (IsApiEndpoint(request.Path.Value))
            {
                LogApiMetrics(request, response, elapsedMs);
            }
        }
    }

    private static bool IsApiEndpoint(string? path)
    {
        return !string.IsNullOrEmpty(path) && 
               (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/health", StringComparison.OrdinalIgnoreCase));
    }

    private void LogApiMetrics(HttpRequest request, HttpResponse response, long elapsedMs)
    {
        var endpoint = GetEndpointName(request);
        var statusCategory = GetStatusCodeCategory(response.StatusCode);

        _logger.LogInformation("API Metrics - Endpoint: {Endpoint}, Status: {StatusCategory}, Duration: {ElapsedMs}ms", 
            endpoint, statusCategory, elapsedMs);

        // Log memory usage for long-running requests
        if (elapsedMs > _slowRequestThresholdMs * 2)
        {
            LogMemoryUsage();
        }
    }

    private static string GetEndpointName(HttpRequest request)
    {
        var path = request.Path.Value ?? "";
        var method = request.Method;

        // Extract endpoint pattern (replace IDs with placeholders)
        var endpoint = path
            .ToLowerInvariant()
            .Replace("/api/v1", "/api")
            .Replace("/api/v2", "/api");

        // Replace GUIDs and numeric IDs with placeholders
        endpoint = System.Text.RegularExpressions.Regex.Replace(endpoint, 
            @"/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", "/{id}");
        endpoint = System.Text.RegularExpressions.Regex.Replace(endpoint, 
            @"/\d+", "/{id}");

        return $"{method} {endpoint}";
    }

    private static string GetStatusCodeCategory(int statusCode)
    {
        return statusCode switch
        {
            >= 200 and < 300 => "Success",
            >= 300 and < 400 => "Redirect",
            >= 400 and < 500 => "ClientError",
            >= 500 => "ServerError",
            _ => "Unknown"
        };
    }

    private void LogMemoryUsage()
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var memoryUsage = new
            {
                WorkingSetMB = Math.Round(process.WorkingSet64 / 1024.0 / 1024.0, 2),
                PrivateMemoryMB = Math.Round(process.PrivateMemorySize64 / 1024.0 / 1024.0, 2),
                GCTotalMemoryMB = Math.Round(GC.GetTotalMemory(false) / 1024.0 / 1024.0, 2)
            };

            _logger.LogInformation("Memory Usage: {MemoryUsage}", memoryUsage);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to log memory usage");
        }
    }
}