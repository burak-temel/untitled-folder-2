using RabbitMQ.Client;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Connection;

/// <summary>
/// Interface for managing RabbitMQ connections with pooling and recovery
/// </summary>
public interface IRabbitMqConnectionManager : IDisposable
{
    /// <summary>
    /// Gets a connection from the pool
    /// </summary>
    IConnection GetConnection();

    /// <summary>
    /// Gets a channel from the connection pool
    /// </summary>
    IModel GetChannel();

    /// <summary>
    /// Returns a channel to the pool
    /// </summary>
    void ReturnChannel(IModel channel);

    /// <summary>
    /// Checks if the connection is healthy
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Event fired when connection is lost
    /// </summary>
    event EventHandler<ConnectionLostEventArgs>? ConnectionLost;

    /// <summary>
    /// Event fired when connection is recovered
    /// </summary>
    event EventHandler<ConnectionRecoveredEventArgs>? ConnectionRecovered;
}

/// <summary>
/// Connection lost event arguments
/// </summary>
public class ConnectionLostEventArgs : EventArgs
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Exception? Exception { get; set; }
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Connection recovered event arguments
/// </summary>
public class ConnectionRecoveredEventArgs : EventArgs
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public TimeSpan DownTime { get; set; }
    public int AttemptCount { get; set; }
}