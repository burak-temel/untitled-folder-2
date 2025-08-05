using Microsoft.Extensions.Logging;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Handlers;

/// <summary>
/// Base class for message handlers with common functionality
/// </summary>
public abstract class MessageHandlerBase<TMessage> : IMessageHandler<TMessage> where TMessage : class
{
    protected readonly ILogger Logger;

    protected MessageHandlerBase(ILogger logger)
    {
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Handles the message with error handling and logging
    /// </summary>
    public async Task HandleAsync(TMessage message, MessageContext context)
    {
        var messageType = typeof(TMessage).Name;
        var correlationId = context.CorrelationId;

        Logger.LogDebug("Starting to handle message {MessageType} with correlation ID {CorrelationId}", 
            messageType, correlationId);

        try
        {
            // Validate message
            await ValidateMessageAsync(message, context);

            // Process message
            await ProcessMessageAsync(message, context);

            Logger.LogDebug("Successfully handled message {MessageType} with correlation ID {CorrelationId}", 
                messageType, correlationId);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error handling message {MessageType} with correlation ID {CorrelationId}: {Error}", 
                messageType, correlationId, ex.Message);

            // Allow derived classes to handle errors
            await OnErrorAsync(message, context, ex);
            
            throw; // Re-throw to let the message bus handle retry logic
        }
    }

    /// <summary>
    /// Validates the incoming message (override in derived classes)
    /// </summary>
    protected virtual Task ValidateMessageAsync(TMessage message, MessageContext context)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Processes the message (must be implemented by derived classes)
    /// </summary>
    protected abstract Task ProcessMessageAsync(TMessage message, MessageContext context);

    /// <summary>
    /// Handles errors that occur during message processing (override in derived classes)
    /// </summary>
    protected virtual Task OnErrorAsync(TMessage message, MessageContext context, Exception exception)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Checks if the message is a duplicate based on correlation ID or message ID
    /// </summary>
    protected virtual async Task<bool> IsDuplicateMessageAsync(TMessage message, MessageContext context)
    {
        // Override in derived classes to implement deduplication logic
        return false;
    }

    /// <summary>
    /// Marks a message as processed to prevent duplicate processing
    /// </summary>
    protected virtual async Task MarkMessageAsProcessedAsync(TMessage message, MessageContext context)
    {
        // Override in derived classes to implement message tracking
        await Task.CompletedTask;
    }
}

/// <summary>
/// Interface for message handlers
/// </summary>
public interface IMessageHandler<in TMessage> where TMessage : class
{
    Task HandleAsync(TMessage message, MessageContext context);
}

/// <summary>
/// Abstract base class for command handlers that support responses
/// </summary>
public abstract class CommandHandlerBase<TCommand, TResponse> : MessageHandlerBase<TCommand>, ICommandHandler<TCommand, TResponse> 
    where TCommand : class 
    where TResponse : class
{
    private readonly IMessageBus _messageBus;

    protected CommandHandlerBase(IMessageBus messageBus, ILogger logger) : base(logger)
    {
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
    }

    protected override async Task ProcessMessageAsync(TCommand command, MessageContext context)
    {
        var response = await ExecuteCommandAsync(command, context);

        // Send response if reply-to is specified
        if (!string.IsNullOrEmpty(context.ReplyTo) && response != null)
        {
            var responseProperties = new MessageProperties
            {
                CorrelationId = context.CorrelationId,
                Headers = new Dictionary<string, object>
                {
                    ["x-response-to"] = typeof(TCommand).Name,
                    ["x-response-type"] = typeof(TResponse).Name,
                    ["x-processed-by"] = Environment.MachineName,
                    ["x-processed-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await _messageBus.PublishAsync(response, "", context.ReplyTo, responseProperties);
            
            Logger.LogDebug("Sent response {ResponseType} for command {CommandType} with correlation ID {CorrelationId}",
                typeof(TResponse).Name, typeof(TCommand).Name, context.CorrelationId);
        }
    }

    /// <summary>
    /// Executes the command and returns a response
    /// </summary>
    protected abstract Task<TResponse> ExecuteCommandAsync(TCommand command, MessageContext context);
}

/// <summary>
/// Interface for command handlers that return responses
/// </summary>
public interface ICommandHandler<in TCommand, TResponse> : IMessageHandler<TCommand> 
    where TCommand : class 
    where TResponse : class
{
    // Inherits HandleAsync from IMessageHandler
}

/// <summary>
/// Abstract base class for event handlers
/// </summary>
public abstract class EventHandlerBase<TEvent> : MessageHandlerBase<TEvent> where TEvent : class
{
    private readonly Dictionary<string, object> _processingMetrics = new();

    protected EventHandlerBase(ILogger logger) : base(logger)
    {
    }

    protected override async Task ProcessMessageAsync(TEvent eventMessage, MessageContext context)
    {
        var startTime = DateTime.UtcNow;
        
        try
        {
            await HandleEventAsync(eventMessage, context);
            
            // Track processing metrics
            var processingTime = DateTime.UtcNow - startTime;
            _processingMetrics["last_processing_time_ms"] = processingTime.TotalMilliseconds;
            _processingMetrics["last_processed_at"] = DateTime.UtcNow.ToString("O");
            _processingMetrics["success_count"] = GetMetricValue("success_count") + 1;
            
            Logger.LogDebug("Event {EventType} processed in {ProcessingTimeMs}ms", 
                typeof(TEvent).Name, processingTime.TotalMilliseconds);
        }
        catch (Exception)
        {
            _processingMetrics["error_count"] = GetMetricValue("error_count") + 1;
            _processingMetrics["last_error_at"] = DateTime.UtcNow.ToString("O");
            throw;
        }
    }

    /// <summary>
    /// Handles the event (must be implemented by derived classes)
    /// </summary>
    protected abstract Task HandleEventAsync(TEvent eventMessage, MessageContext context);

    /// <summary>
    /// Gets processing metrics for monitoring
    /// </summary>
    public IReadOnlyDictionary<string, object> GetMetrics()
    {
        return _processingMetrics.AsReadOnly();
    }

    private long GetMetricValue(string key)
    {
        return _processingMetrics.TryGetValue(key, out var value) && value is long longValue ? longValue : 0L;
    }
}