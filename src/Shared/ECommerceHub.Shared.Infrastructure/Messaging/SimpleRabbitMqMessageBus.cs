using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace ECommerceHub.Shared.Infrastructure.Messaging;

/// <summary>
/// Simplified RabbitMQ implementation of message bus
/// </summary>
public class SimpleRabbitMqMessageBus : IMessageBus, IDisposable
{
    private readonly RabbitMqConfiguration _configuration;
    private readonly ILogger<SimpleRabbitMqMessageBus> _logger;
    private readonly ConnectionFactory _connectionFactory;
    
    private IConnection? _connection;
    private IModel? _channel;
    private bool _disposed;

    public SimpleRabbitMqMessageBus(IOptions<RabbitMqConfiguration> configuration, ILogger<SimpleRabbitMqMessageBus> logger)
    {
        _configuration = configuration.Value ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _connectionFactory = new ConnectionFactory
        {
            HostName = _configuration.HostName,
            Port = _configuration.Port,
            UserName = _configuration.UserName,
            Password = _configuration.Password,
            VirtualHost = _configuration.VirtualHost,
            AutomaticRecoveryEnabled = _configuration.AutomaticRecoveryEnabled,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(_configuration.NetworkRecoveryIntervalSeconds),
            RequestedHeartbeat = TimeSpan.FromSeconds(_configuration.HeartbeatIntervalSeconds)
        };
    }

    public Task PublishAsync<T>(T message, string exchange, string routingKey, CancellationToken cancellationToken = default) where T : class
    {
        return PublishAsync(message, exchange, routingKey, null, cancellationToken);
    }

    public Task PublishAsync<T>(T message, string exchange, string routingKey, MessageProperties? properties, CancellationToken cancellationToken = default) where T : class
    {
        EnsureConnected();

        var messageBody = JsonConvert.SerializeObject(message);
        var body = Encoding.UTF8.GetBytes(messageBody);

        var basicProperties = _channel!.CreateBasicProperties();
        basicProperties.Persistent = properties?.Persistent ?? true;
        basicProperties.CorrelationId = properties?.CorrelationId ?? Guid.NewGuid().ToString();
        
        if (!string.IsNullOrEmpty(properties?.ReplyTo))
        {
            basicProperties.ReplyTo = properties.ReplyTo;
        }

        if (properties?.Headers != null)
        {
            basicProperties.Headers = properties.Headers;
        }

        _channel.BasicPublish(
            exchange: exchange,
            routingKey: routingKey,
            basicProperties: basicProperties,
            body: body);

        _logger.LogDebug("Published message to {Exchange}/{RoutingKey} with correlation ID {CorrelationId}",
            exchange, routingKey, basicProperties.CorrelationId);

        return Task.CompletedTask;
    }

    public Task SubscribeAsync<T>(string queueName, Func<T, MessageContext, Task> handler, CancellationToken cancellationToken = default) where T : class
    {
        EnsureConnected();

        _channel!.QueueDeclare(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (sender, args) =>
        {
            try
            {
                var messageBody = Encoding.UTF8.GetString(args.Body.ToArray());
                var message = JsonConvert.DeserializeObject<T>(messageBody);

                if (message != null)
                {
                    var context = new MessageContext
                    {
                        CorrelationId = args.BasicProperties.CorrelationId,
                        ReplyTo = args.BasicProperties.ReplyTo,
                        Headers = args.BasicProperties.Headers as Dictionary<string, object>,
                        Exchange = args.Exchange,
                        RoutingKey = args.RoutingKey,
                        DeliveryTag = args.DeliveryTag
                    };

                    await handler(message, context);
                }

                _channel.BasicAck(args.DeliveryTag, multiple: false);
                
                _logger.LogDebug("Processed message from {QueueName} with correlation ID {CorrelationId}",
                    queueName, args.BasicProperties.CorrelationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message from {QueueName}", queueName);
                _channel.BasicNack(args.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume(
            queue: queueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Started consuming messages from {QueueName}", queueName);

        return Task.CompletedTask;
    }

    public Task<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, string exchange, string routingKey, TimeSpan? timeout = null, CancellationToken cancellationToken = default) 
        where TRequest : class 
        where TResponse : class
    {
        // For simplicity, this implementation doesn't support request-response pattern
        // This would require implementing a more complex correlation and response handling mechanism
        throw new NotImplementedException("Request-response pattern not implemented in simplified version");
    }

    private void EnsureConnected()
    {
        if (_connection != null && _connection.IsOpen && _channel != null && _channel.IsOpen)
            return;

        try
        {
            _connection = _connectionFactory.CreateConnection();
            _channel = _connection.CreateModel();

            _logger.LogInformation("Connected to RabbitMQ at {HostName}:{Port}", _configuration.HostName, _configuration.Port);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to RabbitMQ");
            throw;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        try
        {
            _channel?.Close();
            _channel?.Dispose();
            _connection?.Close();
            _connection?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disposing RabbitMQ connection");
        }

        _disposed = true;
    }
}