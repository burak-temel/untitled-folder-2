using Microsoft.Extensions.Logging;
using ECommerceHub.Shared.Domain.Events;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;
using ECommerceHub.Shared.Domain.Events.Orders;
using ECommerceHub.Shared.Domain.Events.Stock;
using ECommerceHub.Shared.Domain.Events.Commands;
using ECommerceHub.Shared.Domain.Events.Notifications;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Publishers;

/// <summary>
/// Interface for publishing domain events
/// </summary>
public interface IEventPublisher
{
    /// <summary>
    /// Publishes a domain event
    /// </summary>
    Task PublishEventAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : class, IDomainEvent;

    /// <summary>
    /// Publishes multiple domain events
    /// </summary>
    Task PublishEventsAsync<TEvent>(IEnumerable<TEvent> domainEvents, CancellationToken cancellationToken = default) where TEvent : class, IDomainEvent;
}

/// <summary>
/// Publisher for domain events using topic exchange
/// </summary>
public class EventPublisher : IEventPublisher
{
    private readonly IMessageBus _messageBus;
    private readonly ILogger<EventPublisher> _logger;

    // Event routing key mappings
    private static readonly Dictionary<Type, string> EventRoutingKeys = new()
    {
        { typeof(OrderCreatedEvent), ECommerceTopology.OrderCreatedRoutingKey },
        { typeof(OrderCancelledEvent), ECommerceTopology.OrderCancelledRoutingKey },
        { typeof(OrderShippedEvent), ECommerceTopology.OrderShippedRoutingKey },
        { typeof(LowStockAlertEvent), ECommerceTopology.StockLowRoutingKey },
        { typeof(NotificationSentEvent), "notification.sent" }
    };

    // Exchange mappings for different event types
    private static readonly Dictionary<Type, string> EventExchanges = new()
    {
        { typeof(OrderCreatedEvent), ECommerceTopology.EventsExchange },
        { typeof(OrderCancelledEvent), ECommerceTopology.EventsExchange },
        { typeof(OrderShippedEvent), ECommerceTopology.EventsExchange },
        { typeof(LowStockAlertEvent), ECommerceTopology.EventsExchange },
        { typeof(NotificationSentEvent), ECommerceTopology.MonitoringExchange }
    };

    public EventPublisher(IMessageBus messageBus, ILogger<EventPublisher> logger)
    {
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task PublishEventAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : class, IDomainEvent
    {
        if (domainEvent == null)
        {
            throw new ArgumentNullException(nameof(domainEvent));
        }

        var eventType = typeof(TEvent);
        var routingKey = GetRoutingKey(eventType);
        var exchange = GetExchange(eventType);

        var properties = new MessageProperties
        {
            CorrelationId = domainEvent.EventId.ToString(),
            Headers = new Dictionary<string, object>
            {
                ["x-event-type"] = eventType.Name,
                ["x-event-id"] = domainEvent.EventId.ToString(),
                ["x-occurred-at"] = domainEvent.OccurredAt.ToString("O"),
                ["x-published-by"] = Environment.MachineName,
                ["x-published-at"] = DateTime.UtcNow.ToString("O")
            },
            Priority = GetEventPriority(eventType)
        };

        try
        {
            await _messageBus.PublishAsync(
                domainEvent, 
                exchange, 
                routingKey, 
                properties, 
                cancellationToken);

            _logger.LogInformation("Published event {EventType} with ID {EventId} to routing key {RoutingKey}",
                eventType.Name, domainEvent.EventId, routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType} with ID {EventId}",
                eventType.Name, domainEvent.EventId);
            throw;
        }
    }

    public async Task PublishEventsAsync<TEvent>(IEnumerable<TEvent> domainEvents, CancellationToken cancellationToken = default) where TEvent : class, IDomainEvent
    {
        if (domainEvents == null)
        {
            throw new ArgumentNullException(nameof(domainEvents));
        }

        var events = domainEvents.ToList();
        if (!events.Any())
        {
            return;
        }

        _logger.LogDebug("Publishing {EventCount} events of type {EventType}", events.Count, typeof(TEvent).Name);

        var publishTasks = events.Select(evt => PublishEventAsync(evt, cancellationToken));
        
        try
        {
            await Task.WhenAll(publishTasks);
            _logger.LogInformation("Successfully published {EventCount} events of type {EventType}", 
                events.Count, typeof(TEvent).Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish some events of type {EventType}", typeof(TEvent).Name);
            throw;
        }
    }

    private string GetRoutingKey(Type eventType)
    {
        if (EventRoutingKeys.TryGetValue(eventType, out var routingKey))
        {
            return routingKey;
        }

        // Default routing key based on event type name
        var eventName = eventType.Name;
        if (eventName.EndsWith("Event"))
        {
            eventName = eventName[..^5]; // Remove "Event" suffix
        }

        // Convert PascalCase to dot.separated
        var routingKeyBuilder = new System.Text.StringBuilder();
        for (int i = 0; i < eventName.Length; i++)
        {
            if (i > 0 && char.IsUpper(eventName[i]))
            {
                routingKeyBuilder.Append('.');
            }
            routingKeyBuilder.Append(char.ToLower(eventName[i]));
        }

        return routingKeyBuilder.ToString();
    }

    private string GetExchange(Type eventType)
    {
        if (EventExchanges.TryGetValue(eventType, out var exchange))
        {
            return exchange;
        }

        // Default to events exchange for domain events
        return ECommerceTopology.EventsExchange;
    }

    private int GetEventPriority(Type eventType)
    {
        // Assign priorities based on event criticality
        return eventType.Name switch
        {
            nameof(OrderCreatedEvent) => 8,
            nameof(OrderCancelledEvent) => 6,
            nameof(OrderShippedEvent) => 7,
            nameof(LowStockAlertEvent) => 9, // High priority for inventory alerts
            nameof(NotificationSentEvent) => 4, // Lower priority for monitoring events
            _ => 5 // Default priority
        };
    }
}

/// <summary>
/// Interface for publishing commands via RPC
/// </summary>
public interface ICommandPublisher
{
    /// <summary>
    /// Sends a command and waits for a response
    /// </summary>
    Task<TResponse> SendCommandAsync<TCommand, TResponse>(TCommand command, CancellationToken cancellationToken = default) 
        where TCommand : class 
        where TResponse : class;

    /// <summary>
    /// Sends a command without waiting for a response
    /// </summary>
    Task SendCommandAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class;
}

/// <summary>
/// Publisher for commands using direct exchange for RPC
/// </summary>
public class CommandPublisher : ICommandPublisher
{
    private readonly IMessageBus _messageBus;
    private readonly ILogger<CommandPublisher> _logger;

    // Command routing key mappings
    private static readonly Dictionary<Type, string> CommandRoutingKeys = new()
    {
        { typeof(ReserveStockCommand), ECommerceTopology.StockReserveRoutingKey },
        { typeof(ReleaseStockCommand), ECommerceTopology.StockReleaseRoutingKey },
        { typeof(ProcessPaymentCommand), ECommerceTopology.PaymentProcessRoutingKey }
    };

    public CommandPublisher(IMessageBus messageBus, ILogger<CommandPublisher> logger)
    {
        _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TResponse> SendCommandAsync<TCommand, TResponse>(TCommand command, CancellationToken cancellationToken = default) 
        where TCommand : class 
        where TResponse : class
    {
        if (command == null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        var commandType = typeof(TCommand);
        var routingKey = GetCommandRoutingKey(commandType);
        var timeout = GetCommandTimeout(commandType);

        _logger.LogDebug("Sending command {CommandType} to routing key {RoutingKey} with timeout {Timeout}",
            commandType.Name, routingKey, timeout);

        try
        {
            var response = await _messageBus.RequestAsync<TCommand, TResponse>(
                command, 
                ECommerceTopology.RpcExchange, 
                routingKey, 
                timeout, 
                cancellationToken);

            _logger.LogInformation("Received response {ResponseType} for command {CommandType}",
                typeof(TResponse).Name, commandType.Name);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send command {CommandType} or receive response {ResponseType}",
                commandType.Name, typeof(TResponse).Name);
            throw;
        }
    }

    public async Task SendCommandAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class
    {
        if (command == null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        var commandType = typeof(TCommand);
        var routingKey = GetCommandRoutingKey(commandType);

        var properties = new MessageProperties
        {
            CorrelationId = Guid.NewGuid().ToString(),
            Headers = new Dictionary<string, object>
            {
                ["x-command-type"] = commandType.Name,
                ["x-sent-by"] = Environment.MachineName,
                ["x-sent-at"] = DateTime.UtcNow.ToString("O")
            },
            Priority = GetCommandPriority(commandType)
        };

        try
        {
            await _messageBus.PublishAsync(
                command, 
                ECommerceTopology.RpcExchange, 
                routingKey, 
                properties, 
                cancellationToken);

            _logger.LogInformation("Sent command {CommandType} to routing key {RoutingKey}",
                commandType.Name, routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send command {CommandType}", commandType.Name);
            throw;
        }
    }

    private string GetCommandRoutingKey(Type commandType)
    {
        if (CommandRoutingKeys.TryGetValue(commandType, out var routingKey))
        {
            return routingKey;
        }

        // Default routing key based on command type name
        var commandName = commandType.Name;
        if (commandName.EndsWith("Command"))
        {
            commandName = commandName[..^7]; // Remove "Command" suffix
        }

        return commandName.ToLowerInvariant();
    }

    private TimeSpan GetCommandTimeout(Type commandType)
    {
        // Set timeouts based on command complexity
        return commandType.Name switch
        {
            nameof(ReserveStockCommand) => TimeSpan.FromSeconds(30),
            nameof(ReleaseStockCommand) => TimeSpan.FromSeconds(15),
            nameof(ProcessPaymentCommand) => TimeSpan.FromSeconds(60), // Payment processing may take longer
            _ => TimeSpan.FromSeconds(30) // Default timeout
        };
    }

    private int GetCommandPriority(Type commandType)
    {
        // Assign priorities based on command criticality
        return commandType.Name switch
        {
            nameof(ProcessPaymentCommand) => 10, // Highest priority for payments
            nameof(ReserveStockCommand) => 8,
            nameof(ReleaseStockCommand) => 6,
            _ => 5 // Default priority
        };
    }
}