using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ECommerceHub.ApiGateway.Services;

public interface IEventMonitoringService
{
    void StartMonitoring();
    void StopMonitoring();
    List<MonitoredEvent> GetEventsForFlow(string flowId);
    void TrackFlow(string flowId, string orderId, string productId);
}

public class EventMonitoringService : IEventMonitoringService, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EventMonitoringService> _logger;
    private readonly ConcurrentDictionary<string, FlowEventTracker> _flowTrackers = new();
    private readonly ConcurrentDictionary<string, List<MonitoredEvent>> _eventHistory = new();
    private IConnection? _connection;
    private IModel? _channel;
    private string? _consumerTag;

    public EventMonitoringService(IConfiguration configuration, ILogger<EventMonitoringService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public void StartMonitoring()
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
                Port = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672"),
                UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
                Password = _configuration["RabbitMQ:Password"] ?? "guest"
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            // Declare monitoring exchange
            _channel.ExchangeDeclare("gateway.monitoring", "topic", durable: true);

            // Create temporary queue for monitoring
            var queueName = _channel.QueueDeclare().QueueName;

            // Bind to all events
            _channel.QueueBind(queueName, "gateway.monitoring", "#");

            var consumer = new EventingBasicConsumer(_channel);
            consumer.Received += (sender, args) =>
            {
                try
                {
                    var body = args.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    var routingKey = args.RoutingKey;

                    ProcessEvent(routingKey, message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing event");
                }
            };

            _consumerTag = _channel.BasicConsume(queueName, true, consumer);
            _logger.LogInformation("Event monitoring started");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start event monitoring");
        }
    }

    public void StopMonitoring()
    {
        try
        {
            if (_channel != null && _consumerTag != null)
            {
                _channel.BasicCancel(_consumerTag);
            }

            _channel?.Close();
            _connection?.Close();
            _logger.LogInformation("Event monitoring stopped");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping event monitoring");
        }
    }

    public List<MonitoredEvent> GetEventsForFlow(string flowId)
    {
        return _eventHistory.GetOrAdd(flowId, _ => new List<MonitoredEvent>());
    }

    public void TrackFlow(string flowId, string orderId, string productId)
    {
        _flowTrackers[flowId] = new FlowEventTracker
        {
            FlowId = flowId,
            OrderId = orderId,
            ProductId = productId,
            StartedAt = DateTime.UtcNow
        };

        // Cleanup old flows
        var cutoff = DateTime.UtcNow.AddMinutes(-30);
        var oldFlows = _flowTrackers.Where(x => x.Value.StartedAt < cutoff).Select(x => x.Key).ToList();
        foreach (var key in oldFlows)
        {
            _flowTrackers.TryRemove(key, out _);
            _eventHistory.TryRemove(key, out _);
        }
    }

    private void ProcessEvent(string routingKey, string message)
    {
        try
        {
            var eventData = JsonSerializer.Deserialize<JsonElement>(message);
            
            // Extract order ID and product ID from event
            string? orderId = null;
            string? productId = null;

            if (eventData.TryGetProperty("orderId", out var orderIdElement))
            {
                orderId = orderIdElement.GetString();
            }
            else if (eventData.TryGetProperty("data", out var data) && data.TryGetProperty("orderId", out orderIdElement))
            {
                orderId = orderIdElement.GetString();
            }

            if (eventData.TryGetProperty("productId", out var productIdElement))
            {
                productId = productIdElement.GetString();
            }
            else if (eventData.TryGetProperty("data", out var pData) && pData.TryGetProperty("productId", out productIdElement))
            {
                productId = productIdElement.GetString();
            }

            // Find matching flows
            var matchingFlows = _flowTrackers.Where(x =>
                (orderId != null && x.Value.OrderId == orderId) ||
                (productId != null && x.Value.ProductId == productId)
            ).Select(x => x.Key).ToList();

            foreach (var flowId in matchingFlows)
            {
                var monitoredEvent = new MonitoredEvent
                {
                    RoutingKey = routingKey,
                    EventType = GetEventType(routingKey),
                    Message = GetEventMessage(routingKey, eventData),
                    Data = eventData,
                    Timestamp = DateTime.UtcNow
                };

                _eventHistory.AddOrUpdate(flowId,
                    _ => new List<MonitoredEvent> { monitoredEvent },
                    (_, list) =>
                    {
                        list.Add(monitoredEvent);
                        return list;
                    });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing event with routing key: {RoutingKey}", routingKey);
        }
    }

    private string GetEventType(string routingKey)
    {
        return routingKey switch
        {
            "order.created" => "OrderCreated",
            "stock.reserved" => "StockReserved",
            "stock.reservation.failed" => "StockReservationFailed",
            "order.confirmed" => "OrderConfirmed",
            "order.cancelled" => "OrderCancelled",
            "notification.sent" => "NotificationSent",
            _ => routingKey
        };
    }

    private string GetEventMessage(string routingKey, JsonElement eventData)
    {
        return routingKey switch
        {
            "order.created" => "Order Service published OrderCreated event",
            "stock.reserved" => "Stock Service successfully reserved stock",
            "stock.reservation.failed" => "Stock Service failed to reserve stock",
            "order.confirmed" => "Order Service confirmed the order",
            "order.cancelled" => "Order Service cancelled the order",
            "notification.sent" => "Notification Service sent confirmation email",
            _ => $"Event: {routingKey}"
        };
    }

    public void Dispose()
    {
        StopMonitoring();
    }
}

public class FlowEventTracker
{
    public string FlowId { get; set; } = "";
    public string OrderId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public DateTime StartedAt { get; set; }
}

public class MonitoredEvent
{
    public string RoutingKey { get; set; } = "";
    public string EventType { get; set; } = "";
    public string Message { get; set; } = "";
    public JsonElement Data { get; set; }
    public DateTime Timestamp { get; set; }
}