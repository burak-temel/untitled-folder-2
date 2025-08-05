namespace ECommerceHub.Shared.Infrastructure.Messaging;

/// <summary>
/// Interface for message bus operations
/// </summary>
public interface IMessageBus
{
    /// <summary>
    /// Publishes a message to the specified exchange
    /// </summary>
    Task PublishAsync<T>(T message, string exchange, string routingKey, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Publishes a message with additional properties
    /// </summary>
    Task PublishAsync<T>(T message, string exchange, string routingKey, MessageProperties? properties, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Subscribes to messages from a queue
    /// </summary>
    Task SubscribeAsync<T>(string queueName, Func<T, MessageContext, Task> handler, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Sends a request and waits for a response (RPC pattern)
    /// </summary>
    Task<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, string exchange, string routingKey, TimeSpan? timeout = null, CancellationToken cancellationToken = default) 
        where TRequest : class 
        where TResponse : class;
}

/// <summary>
/// Additional properties for messages
/// </summary>
public class MessageProperties
{
    public string? CorrelationId { get; set; }
    public string? ReplyTo { get; set; }
    public DateTime? Expiration { get; set; }
    public Dictionary<string, object>? Headers { get; set; }
    public int Priority { get; set; } = 0;
    public bool Persistent { get; set; } = true;
}

/// <summary>
/// Context information for message handling
/// </summary>
public class MessageContext
{
    public string? CorrelationId { get; set; }
    public string? ReplyTo { get; set; }
    public Dictionary<string, object>? Headers { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public string? Exchange { get; set; }
    public string? RoutingKey { get; set; }
    public ulong DeliveryTag { get; set; }
}