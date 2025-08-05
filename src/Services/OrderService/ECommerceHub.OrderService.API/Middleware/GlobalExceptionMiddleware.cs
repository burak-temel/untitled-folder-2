using System.Net;
using System.Text.Json;
using ECommerceHub.OrderService.Application.Exceptions;
using ECommerceHub.Shared.Common.Exceptions;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.OrderService.API.Middleware;

/// <summary>
/// Global exception handling middleware
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred while processing the request");
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var response = context.Response;
        response.ContentType = "application/json";

        var apiResponse = exception switch
        {
            OrderNotFoundException ex => CreateNotFoundResponse(ex.Message),
            InvalidOrderOperationException ex => CreateBadRequestResponse(ex.Message),
            OrderValidationException ex => CreateValidationErrorResponse(ex),
            InsufficientStockException ex => CreateConflictResponse(ex.Message),
            CustomerValidationException ex => CreateBadRequestResponse(ex.Message),
            PaymentProcessingException ex => CreateServiceUnavailableResponse(ex.Message),
            ExternalServiceException ex => CreateServiceUnavailableResponse($"External service error: {ex.Message}"),
            OrderBusinessRuleException ex => CreateBadRequestResponse(ex.Message),
            ValidationException ex => CreateValidationErrorResponse(ex),
            DomainException ex => CreateBadRequestResponse(ex.Message),
            ArgumentException ex => CreateBadRequestResponse(ex.Message),
            InvalidOperationException ex => CreateBadRequestResponse(ex.Message),
            UnauthorizedAccessException => CreateUnauthorizedResponse(),
            NotImplementedException => CreateNotImplementedResponse(),
            TimeoutException => CreateRequestTimeoutResponse(),
            TaskCanceledException => CreateRequestTimeoutResponse(),
            OperationCanceledException => CreateRequestTimeoutResponse(),
            _ => CreateInternalServerErrorResponse()
        };

        response.StatusCode = GetStatusCode(exception);

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        var jsonResult = JsonSerializer.Serialize(apiResponse, jsonOptions);
        await response.WriteAsync(jsonResult);
    }

    private static ApiResponse CreateNotFoundResponse(string message)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateBadRequestResponse(string message)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateValidationErrorResponse(ValidationException validationException)
    {
        return new ApiResponse
        {
            Success = false,
            Message = "Validation failed",
            Errors = validationException.Errors?.SelectMany(kvp => kvp.Value).ToArray(),
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateValidationErrorResponse(OrderValidationException validationException)
    {
        var errors = new Dictionary<string, string[]>();
        
        if (validationException.Errors?.Any() == true)
        {
            errors = validationException.Errors;
        }
        else if (!string.IsNullOrEmpty(validationException.Message))
        {
            errors["General"] = new[] { validationException.Message };
        }

        return new ApiResponse
        {
            Success = false,
            Message = "Validation failed",
            Errors = errors?.SelectMany(kvp => kvp.Value).ToArray(),
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateConflictResponse(string message)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateServiceUnavailableResponse(string message)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateUnauthorizedResponse()
    {
        return new ApiResponse
        {
            Success = false,
            Message = "Unauthorized access",
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateNotImplementedResponse()
    {
        return new ApiResponse
        {
            Success = false,
            Message = "Feature not implemented",
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateRequestTimeoutResponse()
    {
        return new ApiResponse
        {
            Success = false,
            Message = "Request timed out",
            Timestamp = DateTime.UtcNow
        };
    }

    private static ApiResponse CreateInternalServerErrorResponse()
    {
        return new ApiResponse
        {
            Success = false,
            Message = "An internal server error occurred",
            Timestamp = DateTime.UtcNow
        };
    }

    private static int GetStatusCode(Exception exception)
    {
        return exception switch
        {
            OrderNotFoundException => (int)HttpStatusCode.NotFound,
            OrderValidationException => (int)HttpStatusCode.BadRequest,
            InvalidOrderOperationException => (int)HttpStatusCode.BadRequest,
            InsufficientStockException => (int)HttpStatusCode.Conflict,
            CustomerValidationException => (int)HttpStatusCode.BadRequest,
            PaymentProcessingException => (int)HttpStatusCode.BadGateway,
            ExternalServiceException => (int)HttpStatusCode.ServiceUnavailable,
            OrderBusinessRuleException => (int)HttpStatusCode.BadRequest,
            ArgumentException => (int)HttpStatusCode.BadRequest,
            UnauthorizedAccessException => (int)HttpStatusCode.Unauthorized,
            NotImplementedException => (int)HttpStatusCode.NotImplemented,
            TimeoutException => (int)HttpStatusCode.RequestTimeout,
            _ => (int)HttpStatusCode.InternalServerError
        };
    }
}