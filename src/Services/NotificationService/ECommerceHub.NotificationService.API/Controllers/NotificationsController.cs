using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceHub.NotificationService.API.Controllers;

/// <summary>
/// Controller for managing notifications
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        INotificationService notificationService,
        ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Sends a notification immediately
    /// </summary>
    /// <param name="request">Notification request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Notification response</returns>
    [HttpPost("send")]
    [ProducesResponseType(typeof(NotificationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<NotificationResponseDto>> SendNotificationAsync(
        [FromBody] SendNotificationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Sending notification to {RecipientCount} recipients using template {TemplateId}", 
                request.Recipients.Count, request.TemplateId);

            var result = await _notificationService.SendNotificationAsync(request, cancellationToken);
            
            _logger.LogInformation("Notification {NotificationId} sent with status {Status}", 
                result.NotificationId, result.Status);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid notification request");
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending notification");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while sending the notification",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Schedules a notification for future delivery
    /// </summary>
    /// <param name="request">Schedule notification request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Notification response</returns>
    [HttpPost("schedule")]
    [ProducesResponseType(typeof(NotificationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<NotificationResponseDto>> ScheduleNotificationAsync(
        [FromBody] ScheduleNotificationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Scheduling notification to {RecipientId} for {ScheduledAt}", 
                request.RecipientId, request.ScheduledAt);

            var result = await _notificationService.ScheduleNotificationAsync(request, cancellationToken);
            
            _logger.LogInformation("Notification {NotificationId} scheduled for {ScheduledAt}", 
                result.NotificationId, result.ScheduledAt);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid schedule notification request");
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error scheduling notification");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while scheduling the notification",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Sends multiple notifications in bulk
    /// </summary>
    /// <param name="request">Bulk notification request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Bulk notification response</returns>
    [HttpPost("bulk")]
    [ProducesResponseType(typeof(BulkNotificationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<BulkNotificationResponseDto>> SendBulkNotificationsAsync(
        [FromBody] BulkNotificationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Sending bulk notifications: {Count} notifications using template {TemplateId}", 
                request.Notifications.Count, request.TemplateId);

            var result = await _notificationService.SendBulkNotificationsAsync(request, cancellationToken);
            
            _logger.LogInformation("Bulk notifications completed: {SuccessCount} successful, {FailureCount} failed", 
                result.SuccessCount, result.FailureCount);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid bulk notification request");
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending bulk notifications");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while sending bulk notifications",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Gets notification status by ID
    /// </summary>
    /// <param name="id">Notification ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Notification status</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(NotificationStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<NotificationStatusDto>> GetNotificationStatusAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _notificationService.GetNotificationStatusAsync(id, cancellationToken);
            
            if (result == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Notification Not Found",
                    Detail = $"Notification with ID {id} was not found",
                    Status = StatusCodes.Status404NotFound
                });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting notification status for {NotificationId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrieving notification status",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Gets notification history for a user
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <param name="page">Page number</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Notification history</returns>
    [HttpGet("history/{userId}")]
    [ProducesResponseType(typeof(List<NotificationHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<NotificationHistoryDto>>> GetNotificationHistoryAsync(
        string userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Invalid Request",
                    Detail = "User ID cannot be empty",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Invalid Request",
                    Detail = "Invalid page or pageSize parameters",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            var result = await _notificationService.GetNotificationHistoryAsync(userId, page, pageSize, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting notification history for user {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrieving notification history",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Cancels a scheduled notification
    /// </summary>
    /// <param name="id">Notification ID</param>
    /// <param name="reason">Cancellation reason</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Success status</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<bool>> CancelNotificationAsync(
        Guid id,
        [FromQuery] string? reason = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _notificationService.CancelNotificationAsync(id, reason, cancellationToken);
            
            if (!result)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Notification Not Found",
                    Detail = $"Notification with ID {id} was not found or cannot be cancelled",
                    Status = StatusCodes.Status404NotFound
                });
            }

            _logger.LogInformation("Notification {NotificationId} cancelled. Reason: {Reason}", id, reason);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling notification {NotificationId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while cancelling the notification",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Retries a failed notification
    /// </summary>
    /// <param name="id">Notification ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Notification response</returns>
    [HttpPost("{id:guid}/retry")]
    [ProducesResponseType(typeof(NotificationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<NotificationResponseDto>> RetryNotificationAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _notificationService.RetryNotificationAsync(id, cancellationToken);
            
            _logger.LogInformation("Notification {NotificationId} retry initiated with status {Status}", 
                result.NotificationId, result.Status);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid retry request for notification {NotificationId}", id);
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot retry notification {NotificationId}", id);
            return BadRequest(new ProblemDetails
            {
                Title = "Cannot Retry",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrying notification {NotificationId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrying the notification",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Gets notification statistics
    /// </summary>
    /// <param name="fromDate">Start date for statistics</param>
    /// <param name="toDate">End date for statistics</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Notification statistics</returns>
    [HttpGet("statistics")]
    [ProducesResponseType(typeof(NotificationStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<NotificationStatisticsDto>> GetNotificationStatisticsAsync(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _notificationService.GetNotificationStatisticsAsync(fromDate, toDate, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting notification statistics");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrieving notification statistics",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Gets delivery analytics
    /// </summary>
    /// <param name="channel">Notification channel filter</param>
    /// <param name="fromDate">Start date for analytics</param>
    /// <param name="toDate">End date for analytics</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Delivery analytics</returns>
    [HttpGet("analytics")]
    [ProducesResponseType(typeof(List<DeliveryAnalyticsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<DeliveryAnalyticsDto>>> GetDeliveryAnalyticsAsync(
        [FromQuery] NotificationChannel? channel = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _notificationService.GetDeliveryAnalyticsAsync(channel, fromDate, toDate, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting delivery analytics");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrieving delivery analytics",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }
}