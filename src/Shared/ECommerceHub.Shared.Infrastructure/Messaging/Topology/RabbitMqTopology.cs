using RabbitMQ.Client;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Topology;

/// <summary>
/// Exchange configuration
/// </summary>
public class ExchangeConfiguration
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = ExchangeType.Direct;
    public bool Durable { get; set; } = true;
    public bool AutoDelete { get; set; } = false;
    public Dictionary<string, object>? Arguments { get; set; }
}

/// <summary>
/// Queue configuration
/// </summary>
public class QueueConfiguration
{
    public string Name { get; set; } = string.Empty;
    public bool Durable { get; set; } = true;
    public bool Exclusive { get; set; } = false;
    public bool AutoDelete { get; set; } = false;
    public Dictionary<string, object>? Arguments { get; set; }
    public string? DeadLetterExchange { get; set; }
    public string? DeadLetterRoutingKey { get; set; }
    public int? MessageTtlMilliseconds { get; set; }
    public int? MaxPriority { get; set; }
    public int? MaxLength { get; set; }
}

/// <summary>
/// Binding configuration
/// </summary>
public class BindingConfiguration
{
    public string QueueName { get; set; } = string.Empty;
    public string ExchangeName { get; set; } = string.Empty;
    public string RoutingKey { get; set; } = string.Empty;
    public Dictionary<string, object>? Arguments { get; set; }
}

/// <summary>
/// Complete RabbitMQ topology configuration
/// </summary>
public class TopologyConfiguration
{
    public List<ExchangeConfiguration> Exchanges { get; set; } = new();
    public List<QueueConfiguration> Queues { get; set; } = new();
    public List<BindingConfiguration> Bindings { get; set; } = new();
}

/// <summary>
/// Predefined topology for e-commerce messaging
/// </summary>
public static class ECommerceTopology
{
    public const string EventsExchange = "ecommerce.events";
    public const string RpcExchange = "ecommerce.rpc";
    public const string DeadLetterExchange = "ecommerce.dlx";
    public const string MonitoringExchange = "gateway.monitoring";

    // Queue names
    public const string NotificationQueue = "notification.queue";
    public const string StockOrderCreatedQueue = "stock.order.created.queue";
    public const string StockOrderConfirmedQueue = "stock.order.confirmed.queue";
    public const string StockReservationQueue = "stock.reservation.queue";
    public const string StockReleaseQueue = "stock.release.queue";
    public const string PaymentProcessingQueue = "payment.processing.queue";
    public const string OrderStockResponseQueue = "order.stock.response.queue";
    public const string OrderPaymentResponseQueue = "order.payment.response.queue";
    public const string DeadLetterQueue = "dead.letter.queue";

    // Routing keys
    public const string OrderCreatedRoutingKey = "order.created";
    public const string OrderConfirmedRoutingKey = "order.confirmed";
    public const string OrderCancelledRoutingKey = "order.cancelled";
    public const string OrderShippedRoutingKey = "order.shipped";
    public const string StockLowRoutingKey = "stock.low";
    public const string StockReserveRoutingKey = "order.stock.reserve";
    public const string StockReleaseRoutingKey = "order.stock.release";
    public const string PaymentProcessRoutingKey = "order.payment.process";
    public const string StockReservedRoutingKey = "stock.order.reserved";
    public const string StockFailedRoutingKey = "stock.order.failed";
    public const string PaymentProcessedRoutingKey = "payment.order.processed";
    public const string PaymentFailedRoutingKey = "payment.order.failed";

    /// <summary>
    /// Gets the complete e-commerce topology configuration
    /// </summary>
    public static TopologyConfiguration GetConfiguration()
    {
        return new TopologyConfiguration
        {
            Exchanges = GetExchanges(),
            Queues = GetQueues(),
            Bindings = GetBindings()
        };
    }

    private static List<ExchangeConfiguration> GetExchanges()
    {
        return new List<ExchangeConfiguration>
        {
            new()
            {
                Name = EventsExchange,
                Type = ExchangeType.Topic,
                Durable = true,
                AutoDelete = false
            },
            new()
            {
                Name = RpcExchange,
                Type = ExchangeType.Direct,
                Durable = true,
                AutoDelete = false
            },
            new()
            {
                Name = DeadLetterExchange,
                Type = ExchangeType.Direct,
                Durable = true,
                AutoDelete = false
            },
            new()
            {
                Name = MonitoringExchange,
                Type = ExchangeType.Topic,
                Durable = true,
                AutoDelete = false
            }
        };
    }

    private static List<QueueConfiguration> GetQueues()
    {
        var commonArgs = new Dictionary<string, object>
        {
            { "x-dead-letter-exchange", DeadLetterExchange },
            { "x-dead-letter-routing-key", "dlq" }
        };

        return new List<QueueConfiguration>
        {
            // Event queues
            new()
            {
                Name = NotificationQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 3600000 }, // 1 hour TTL
                    { "x-max-priority", 10 }
                },
                DeadLetterExchange = DeadLetterExchange,
                DeadLetterRoutingKey = "dlq",
                MessageTtlMilliseconds = 3600000,
                MaxPriority = 10
            },
            new()
            {
                Name = StockOrderCreatedQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 1800000 }, // 30 minutes TTL
                    { "x-max-priority", 10 }
                },
                DeadLetterExchange = DeadLetterExchange,
                DeadLetterRoutingKey = "dlq",
                MessageTtlMilliseconds = 1800000,
                MaxPriority = 10
            },
            new()
            {
                Name = StockOrderConfirmedQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 1800000 }, // 30 minutes TTL
                    { "x-max-priority", 10 }
                },
                DeadLetterExchange = DeadLetterExchange,
                DeadLetterRoutingKey = "dlq",
                MessageTtlMilliseconds = 1800000,
                MaxPriority = 10
            },

            // RPC queues
            new()
            {
                Name = StockReservationQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 1800000 }, // 30 minutes TTL
                    { "x-max-priority", 10 }
                },
                MessageTtlMilliseconds = 1800000,
                MaxPriority = 10
            },
            new()
            {
                Name = StockReleaseQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 1800000 }, // 30 minutes TTL
                    { "x-max-priority", 5 }
                },
                MessageTtlMilliseconds = 1800000,
                MaxPriority = 5
            },
            new()
            {
                Name = PaymentProcessingQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 1800000 }, // 30 minutes TTL
                    { "x-max-priority", 10 }
                },
                MessageTtlMilliseconds = 1800000,
                MaxPriority = 10
            },
            new()
            {
                Name = OrderStockResponseQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 900000 }, // 15 minutes TTL
                    { "x-max-priority", 10 }
                },
                MessageTtlMilliseconds = 900000,
                MaxPriority = 10
            },
            new()
            {
                Name = OrderPaymentResponseQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>(commonArgs)
                {
                    { "x-message-ttl", 900000 }, // 15 minutes TTL
                    { "x-max-priority", 10 }
                },
                MessageTtlMilliseconds = 900000,
                MaxPriority = 10
            },

            // Dead letter queue
            new()
            {
                Name = DeadLetterQueue,
                Durable = true,
                Arguments = new Dictionary<string, object>
                {
                    { "x-message-ttl", 86400000 } // 24 hours TTL for DLQ
                },
                MessageTtlMilliseconds = 86400000
            }
        };
    }

    private static List<BindingConfiguration> GetBindings()
    {
        return new List<BindingConfiguration>
        {
            // Event bindings (Topic exchange)
            new() { QueueName = NotificationQueue, ExchangeName = EventsExchange, RoutingKey = OrderCreatedRoutingKey },
            new() { QueueName = NotificationQueue, ExchangeName = EventsExchange, RoutingKey = OrderCancelledRoutingKey },
            new() { QueueName = NotificationQueue, ExchangeName = EventsExchange, RoutingKey = OrderShippedRoutingKey },
            new() { QueueName = NotificationQueue, ExchangeName = EventsExchange, RoutingKey = StockLowRoutingKey },
            
            // Stock service bindings
            new() { QueueName = StockOrderCreatedQueue, ExchangeName = EventsExchange, RoutingKey = OrderCreatedRoutingKey },
            new() { QueueName = StockOrderConfirmedQueue, ExchangeName = EventsExchange, RoutingKey = OrderConfirmedRoutingKey },

            // RPC bindings (Direct exchange)
            new() { QueueName = StockReservationQueue, ExchangeName = RpcExchange, RoutingKey = StockReserveRoutingKey },
            new() { QueueName = StockReleaseQueue, ExchangeName = RpcExchange, RoutingKey = StockReleaseRoutingKey },
            new() { QueueName = PaymentProcessingQueue, ExchangeName = RpcExchange, RoutingKey = PaymentProcessRoutingKey },
            new() { QueueName = OrderStockResponseQueue, ExchangeName = RpcExchange, RoutingKey = StockReservedRoutingKey },
            new() { QueueName = OrderStockResponseQueue, ExchangeName = RpcExchange, RoutingKey = StockFailedRoutingKey },
            new() { QueueName = OrderPaymentResponseQueue, ExchangeName = RpcExchange, RoutingKey = PaymentProcessedRoutingKey },
            new() { QueueName = OrderPaymentResponseQueue, ExchangeName = RpcExchange, RoutingKey = PaymentFailedRoutingKey },

            // Dead letter binding
            new() { QueueName = DeadLetterQueue, ExchangeName = DeadLetterExchange, RoutingKey = "dlq" }
        };
    }
}