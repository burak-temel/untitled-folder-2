using Microsoft.AspNetCore.Mvc;
using ECommerceHub.Shared.Infrastructure.Messaging.Monitoring;
using ECommerceHub.Shared.Infrastructure.Messaging;

namespace ECommerceHub.NotificationService.API.Controllers;

/// <summary>
/// Controller for messaging monitoring and dead letter queue management
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class MessagingMonitoringController : ControllerBase
{
    private readonly IMessageFlowMonitor _messageFlowMonitor;
    private readonly IDeadLetterQueueProcessor _deadLetterQueueProcessor;
    private readonly ILogger<MessagingMonitoringController> _logger;

    public MessagingMonitoringController(
        IMessageFlowMonitor messageFlowMonitor,
        IDeadLetterQueueProcessor deadLetterQueueProcessor,
        ILogger<MessagingMonitoringController> logger)
    {
        _messageFlowMonitor = messageFlowMonitor ?? throw new ArgumentNullException(nameof(messageFlowMonitor));
        _deadLetterQueueProcessor = deadLetterQueueProcessor ?? throw new ArgumentNullException(nameof(deadLetterQueueProcessor));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets message flow for a specific correlation ID
    /// </summary>
    [HttpGet("flows/{correlationId}")]
    public async Task<ActionResult<MessageFlowEntry>> GetMessageFlow(string correlationId)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return BadRequest("Correlation ID is required");
        }

        var flow = await _messageFlowMonitor.GetMessageFlow(correlationId);
        if (flow == null)
        {
            return NotFound($"Message flow not found for correlation ID: {correlationId}");
        }

        return Ok(flow);
    }

    /// <summary>
    /// Gets message flows for a specific message type
    /// </summary>
    [HttpGet("flows")]
    public async Task<ActionResult<IEnumerable<MessageFlowEntry>>> GetMessageFlows(
        [FromQuery] string messageType,
        [FromQuery] int? timeRangeHours = 24)
    {
        if (string.IsNullOrWhiteSpace(messageType))
        {
            return BadRequest("Message type is required");
        }

        var timeRange = timeRangeHours.HasValue ? (TimeSpan?)TimeSpan.FromHours(timeRangeHours.Value) : null;
        var flows = await _messageFlowMonitor.GetMessageFlows(messageType, timeRange);

        return Ok(flows);
    }

    /// <summary>
    /// Gets aggregated metrics for a specific message type and routing key
    /// </summary>
    [HttpGet("metrics")]
    public async Task<ActionResult<MessageFlowMetrics>> GetMetrics(
        [FromQuery] string messageType,
        [FromQuery] string routingKey)
    {
        if (string.IsNullOrWhiteSpace(messageType))
        {
            return BadRequest("Message type is required");
        }

        if (string.IsNullOrWhiteSpace(routingKey))
        {
            return BadRequest("Routing key is required");
        }

        var metrics = await _messageFlowMonitor.GetMetrics(messageType, routingKey);
        return Ok(metrics);
    }

    /// <summary>
    /// Gets all aggregated metrics
    /// </summary>
    [HttpGet("metrics/all")]
    public async Task<ActionResult<Dictionary<string, MessageFlowMetrics>>> GetAllMetrics()
    {
        var metrics = await _messageFlowMonitor.GetAllMetrics();
        return Ok(metrics);
    }

    /// <summary>
    /// Gets dead letter queue messages
    /// </summary>
    [HttpGet("dlq/messages")]
    public async Task<ActionResult<IEnumerable<DeadLetterMessage>>> GetDeadLetterMessages(
        [FromQuery] int limit = 100)
    {
        if (limit <= 0 || limit > 1000)
        {
            return BadRequest("Limit must be between 1 and 1000");
        }

        var messages = await _deadLetterQueueProcessor.GetDeadLetterMessages(limit);
        return Ok(messages);
    }

    /// <summary>
    /// Gets dead letter queue statistics
    /// </summary>
    [HttpGet("dlq/statistics")]
    public async Task<ActionResult<Dictionary<string, int>>> GetDeadLetterStatistics()
    {
        var statistics = await _deadLetterQueueProcessor.GetDeadLetterStatistics();
        return Ok(statistics);
    }

    /// <summary>
    /// Reprocesses a specific dead letter message
    /// </summary>
    [HttpPost("dlq/reprocess/{correlationId}")]
    public async Task<ActionResult> ReprocessMessage(
        string correlationId,
        [FromBody] ReprocessMessageRequest request)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return BadRequest("Correlation ID is required");
        }

        if (request == null || string.IsNullOrWhiteSpace(request.TargetExchange) || string.IsNullOrWhiteSpace(request.TargetRoutingKey))
        {
            return BadRequest("Target exchange and routing key are required");
        }

        var result = await _deadLetterQueueProcessor.ReprocessMessage(
            correlationId, 
            request.TargetExchange, 
            request.TargetRoutingKey);

        if (!result)
        {
            return NotFound($"Failed to reprocess message with correlation ID: {correlationId}");
        }

        _logger.LogInformation("Successfully reprocessed message {CorrelationId} to {Exchange}/{RoutingKey}",
            correlationId, request.TargetExchange, request.TargetRoutingKey);

        return Ok(new { message = "Message reprocessed successfully", correlationId });
    }

    /// <summary>
    /// Reprocesses all dead letter messages of a specific type
    /// </summary>
    [HttpPost("dlq/reprocess-all")]
    public async Task<ActionResult> ReprocessAllMessages([FromBody] ReprocessAllMessagesRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.MessageType))
        {
            return BadRequest("Message type is required");
        }

        var result = await _deadLetterQueueProcessor.ReprocessAllMessages(request.MessageType);

        if (!result)
        {
            return BadRequest($"No messages of type {request.MessageType} were reprocessed");
        }

        _logger.LogInformation("Successfully reprocessed all messages of type {MessageType}", request.MessageType);

        return Ok(new { message = $"All messages of type {request.MessageType} reprocessed successfully" });
    }

    /// <summary>
    /// Purges old dead letter messages
    /// </summary>
    [HttpDelete("dlq/purge")]
    public async Task<ActionResult> PurgeOldMessages([FromQuery] int olderThanHours = 48)
    {
        if (olderThanHours <= 0)
        {
            return BadRequest("olderThanHours must be greater than 0");
        }

        var removedCount = await _deadLetterQueueProcessor.PurgeOldMessages(TimeSpan.FromHours(olderThanHours));

        _logger.LogInformation("Purged {Count} old dead letter messages older than {Hours} hours", 
            removedCount, olderThanHours);

        return Ok(new { message = $"Purged {removedCount} old messages", removedCount });
    }

    /// <summary>
    /// Cleans up old message flow entries
    /// </summary>
    [HttpDelete("flows/cleanup")]
    public async Task<ActionResult> CleanupOldFlows()
    {
        await _messageFlowMonitor.CleanupOldEntries();
        
        _logger.LogInformation("Cleaned up old message flow entries");
        
        return Ok(new { message = "Old message flow entries cleaned up successfully" });
    }

    /// <summary>
    /// Gets health status of messaging system
    /// </summary>
    [HttpGet("health")]
    public async Task<ActionResult> GetHealthStatus()
    {
        var dlqStats = await _deadLetterQueueProcessor.GetDeadLetterStatistics();
        var allMetrics = await _messageFlowMonitor.GetAllMetrics();

        var totalMessages = allMetrics.Values.Sum(m => m.TotalMessages);
        var totalFailures = allMetrics.Values.Sum(m => m.FailedMessages);
        var totalDlqMessages = dlqStats.GetValueOrDefault("total_messages", 0);
        
        var overallSuccessRate = totalMessages > 0 ? ((double)(totalMessages - totalFailures) / totalMessages) * 100 : 100;
        
        var healthStatus = new
        {
            status = totalDlqMessages > 50 || overallSuccessRate < 95 ? "unhealthy" : "healthy",
            metrics = new
            {
                totalMessages,
                totalFailures,
                totalDlqMessages,
                overallSuccessRate = Math.Round(overallSuccessRate, 2),
                messageTypes = allMetrics.Count
            },
            lastUpdated = DateTime.UtcNow
        };

        return Ok(healthStatus);
    }
}

/// <summary>
/// Request model for reprocessing a single message
/// </summary>
public class ReprocessMessageRequest
{
    public string TargetExchange { get; set; } = string.Empty;
    public string TargetRoutingKey { get; set; } = string.Empty;
}

/// <summary>
/// Request model for reprocessing all messages of a type
/// </summary>
public class ReprocessAllMessagesRequest
{
    public string MessageType { get; set; } = string.Empty;
}