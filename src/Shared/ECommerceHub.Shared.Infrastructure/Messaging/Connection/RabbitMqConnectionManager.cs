using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Collections.Concurrent;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Connection;

/// <summary>
/// Configuration for connection pooling
/// </summary>
public class ConnectionPoolConfiguration
{
    /// <summary>
    /// Maximum number of connections in the pool
    /// </summary>
    public int MaxConnections { get; set; } = 10;

    /// <summary>
    /// Maximum number of channels per connection
    /// </summary>
    public int MaxChannelsPerConnection { get; set; } = 20;

    /// <summary>
    /// Connection idle timeout in minutes
    /// </summary>
    public int ConnectionIdleTimeoutMinutes { get; set; } = 30;

    /// <summary>
    /// Channel idle timeout in minutes
    /// </summary>
    public int ChannelIdleTimeoutMinutes { get; set; } = 15;

    /// <summary>
    /// Health check interval in seconds
    /// </summary>
    public int HealthCheckIntervalSeconds { get; set; } = 30;
}

/// <summary>
/// RabbitMQ connection manager with pooling and automatic recovery
/// </summary>
public class RabbitMqConnectionManager : IRabbitMqConnectionManager
{
    private readonly RabbitMqConfiguration _configuration;
    private readonly ConnectionPoolConfiguration _poolConfiguration;
    private readonly ILogger<RabbitMqConnectionManager> _logger;
    private readonly ConnectionFactory _connectionFactory;
    
    private readonly ConcurrentBag<IConnection> _connections = new();
    private readonly ConcurrentBag<ChannelWrapper> _availableChannels = new();
    private readonly ConcurrentDictionary<string, ChannelWrapper> _activeChannels = new();
    
    private readonly Timer _healthCheckTimer;
    private readonly object _lock = new();
    private volatile bool _disposed = false;
    private DateTime? _connectionLostTime;

    public event EventHandler<ConnectionLostEventArgs>? ConnectionLost;
    public event EventHandler<ConnectionRecoveredEventArgs>? ConnectionRecovered;

    public RabbitMqConnectionManager(
        IOptions<RabbitMqConfiguration> configuration,
        IOptions<ConnectionPoolConfiguration> poolConfiguration,
        ILogger<RabbitMqConnectionManager> logger)
    {
        _configuration = configuration.Value ?? throw new ArgumentNullException(nameof(configuration));
        _poolConfiguration = poolConfiguration.Value ?? throw new ArgumentNullException(nameof(poolConfiguration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _connectionFactory = CreateConnectionFactory();
        
        // Initialize health check timer
        _healthCheckTimer = new Timer(
            PerformHealthCheck, 
            null, 
            TimeSpan.FromSeconds(_poolConfiguration.HealthCheckIntervalSeconds),
            TimeSpan.FromSeconds(_poolConfiguration.HealthCheckIntervalSeconds));

        _logger.LogInformation("RabbitMQ Connection Manager initialized with pool size {MaxConnections}", 
            _poolConfiguration.MaxConnections);
    }

    public bool IsConnected
    {
        get
        {
            lock (_lock)
            {
                return _connections.Any(c => c.IsOpen);
            }
        }
    }

    public IConnection GetConnection()
    {
        lock (_lock)
        {
            // Try to get an existing healthy connection
            var healthyConnection = _connections.FirstOrDefault(c => c.IsOpen);
            if (healthyConnection != null)
            {
                return healthyConnection;
            }

            // Create new connection if pool is not at capacity
            if (_connections.Count < _poolConfiguration.MaxConnections)
            {
                try
                {
                    var connection = CreateConnection();
                    _connections.Add(connection);
                    
                    _logger.LogDebug("Created new connection. Pool size: {PoolSize}", _connections.Count);
                    return connection;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create new connection");
                    HandleConnectionLost(ex);
                    throw;
                }
            }

            // If we reach here, all connections are unhealthy and pool is at capacity
            throw new InvalidOperationException("No healthy connections available and pool is at maximum capacity");
        }
    }

    public IModel GetChannel()
    {
        // Try to get an available channel from the pool
        if (_availableChannels.TryTake(out var channelWrapper) && channelWrapper.Channel.IsOpen)
        {
            var channelId = Guid.NewGuid().ToString();
            channelWrapper.Id = channelId;
            channelWrapper.LastUsed = DateTime.UtcNow;
            
            _activeChannels.TryAdd(channelId, channelWrapper);
            
            _logger.LogDebug("Reused channel {ChannelId} from pool", channelId);
            return channelWrapper.Channel;
        }

        // Create new channel
        try
        {
            var connection = GetConnection();
            var channel = connection.CreateModel();
            
            var newChannelWrapper = new ChannelWrapper
            {
                Id = Guid.NewGuid().ToString(),
                Channel = channel,
                Connection = connection,
                CreatedAt = DateTime.UtcNow,
                LastUsed = DateTime.UtcNow
            };

            _activeChannels.TryAdd(newChannelWrapper.Id, newChannelWrapper);
            
            _logger.LogDebug("Created new channel {ChannelId}", newChannelWrapper.Id);
            return channel;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create channel");
            throw;
        }
    }

    public void ReturnChannel(IModel channel)
    {
        if (channel == null || !channel.IsOpen)
        {
            return;
        }

        // Find the channel wrapper
        var channelWrapper = _activeChannels.Values.FirstOrDefault(cw => cw.Channel == channel);
        if (channelWrapper == null)
        {
            // Channel not tracked, dispose it
            try
            {
                channel.Close();
                channel.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing untracked channel");
            }
            return;
        }

        // Remove from active channels
        _activeChannels.TryRemove(channelWrapper.Id, out _);

        // Return to pool if it's still healthy and not too old
        var channelAge = DateTime.UtcNow - channelWrapper.CreatedAt;
        if (channel.IsOpen && channelAge.TotalMinutes < _poolConfiguration.ChannelIdleTimeoutMinutes)
        {
            channelWrapper.LastUsed = DateTime.UtcNow;
            _availableChannels.Add(channelWrapper);
            _logger.LogDebug("Returned channel {ChannelId} to pool", channelWrapper.Id);
        }
        else
        {
            // Dispose old or unhealthy channel
            try
            {
                channel.Close();
                channel.Dispose();
                _logger.LogDebug("Disposed channel {ChannelId} due to age or health", channelWrapper.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing channel {ChannelId}", channelWrapper.Id);
            }
        }
    }

    private ConnectionFactory CreateConnectionFactory()
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration.HostName,
            Port = _configuration.Port,
            UserName = _configuration.UserName,
            Password = _configuration.Password,
            VirtualHost = _configuration.VirtualHost,
            AutomaticRecoveryEnabled = _configuration.AutomaticRecoveryEnabled,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(_configuration.NetworkRecoveryIntervalSeconds),
            RequestedHeartbeat = TimeSpan.FromSeconds(_configuration.HeartbeatIntervalSeconds),
            RequestedConnectionTimeout = TimeSpan.FromSeconds(_configuration.ConnectionTimeoutSeconds)
        };

        return factory;
    }

    private IConnection CreateConnection()
    {
        var connection = _connectionFactory.CreateConnection();
        
        // Set up connection event handlers
        connection.ConnectionShutdown += OnConnectionShutdown;
        connection.ConnectionBlocked += OnConnectionBlocked;
        connection.ConnectionUnblocked += OnConnectionUnblocked;

        if (connection is IAutorecoveringConnection autoRecoveringConnection)
        {
            autoRecoveringConnection.RecoverySucceeded += OnRecoverySucceeded;
        }

        _logger.LogInformation("Created connection to {HostName}:{Port}", _configuration.HostName, _configuration.Port);
        return connection;
    }

    private void OnConnectionShutdown(object? sender, ShutdownEventArgs e)
    {
        _logger.LogWarning("Connection shutdown: {Reason}", e.ReplyText);
        HandleConnectionLost(new Exception($"Connection shutdown: {e.ReplyText}"));
    }

    private void OnConnectionBlocked(object? sender, ConnectionBlockedEventArgs e)
    {
        _logger.LogWarning("Connection blocked: {Reason}", e.Reason);
    }

    private void OnConnectionUnblocked(object? sender, EventArgs e)
    {
        _logger.LogInformation("Connection unblocked");
    }

    private void OnRecoverySucceeded(object? sender, EventArgs e)
    {
        _logger.LogInformation("Connection recovery succeeded");
        HandleConnectionRecovered();
    }

    private void HandleConnectionLost(Exception exception)
    {
        if (_connectionLostTime == null)
        {
            _connectionLostTime = DateTime.UtcNow;
            
            ConnectionLost?.Invoke(this, new ConnectionLostEventArgs
            {
                Exception = exception,
                Reason = exception.Message
            });
        }
    }

    private void HandleConnectionRecovered()
    {
        if (_connectionLostTime.HasValue)
        {
            var downTime = DateTime.UtcNow - _connectionLostTime.Value;
            _connectionLostTime = null;
            
            ConnectionRecovered?.Invoke(this, new ConnectionRecoveredEventArgs
            {
                DownTime = downTime
            });
        }
    }

    private void PerformHealthCheck(object? state)
    {
        if (_disposed) return;

        try
        {
            CleanupIdleChannels();
            CleanupUnhealthyConnections();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during health check");
        }
    }

    private void CleanupIdleChannels()
    {
        var cutoffTime = DateTime.UtcNow.AddMinutes(-_poolConfiguration.ChannelIdleTimeoutMinutes);
        var channelsToRemove = new List<ChannelWrapper>();

        // Cleanup available channels
        while (_availableChannels.TryTake(out var channelWrapper))
        {
            if (channelWrapper.LastUsed < cutoffTime || !channelWrapper.Channel.IsOpen)
            {
                channelsToRemove.Add(channelWrapper);
            }
            else
            {
                _availableChannels.Add(channelWrapper); // Put back if still valid
            }
        }

        // Dispose removed channels
        foreach (var channelWrapper in channelsToRemove)
        {
            try
            {
                channelWrapper.Channel.Close();
                channelWrapper.Channel.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing idle channel {ChannelId}", channelWrapper.Id);
            }
        }

        if (channelsToRemove.Count > 0)
        {
            _logger.LogDebug("Disposed {Count} idle channels", channelsToRemove.Count);
        }
    }

    private void CleanupUnhealthyConnections()
    {
        lock (_lock)
        {
            var unhealthyConnections = _connections.Where(c => !c.IsOpen).ToList();
            
            foreach (var connection in unhealthyConnections)
            {
                try
                {
                    connection.Dispose();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error disposing unhealthy connection");
                }
            }

            if (unhealthyConnections.Count > 0)
            {
                _logger.LogDebug("Disposed {Count} unhealthy connections", unhealthyConnections.Count);
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _logger.LogInformation("Disposing RabbitMQ Connection Manager");

        _healthCheckTimer?.Dispose();

        // Dispose all channels
        foreach (var channelWrapper in _activeChannels.Values.Concat(_availableChannels))
        {
            try
            {
                channelWrapper.Channel.Close();
                channelWrapper.Channel.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing channel during shutdown");
            }
        }

        // Dispose all connections
        foreach (var connection in _connections)
        {
            try
            {
                connection.Close();
                connection.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing connection during shutdown");
            }
        }

        _logger.LogInformation("RabbitMQ Connection Manager disposed");
    }
}

/// <summary>
/// Wrapper for tracking channel metadata
/// </summary>
internal class ChannelWrapper
{
    public string Id { get; set; } = string.Empty;
    public IModel Channel { get; set; } = null!;
    public IConnection Connection { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime LastUsed { get; set; }
}