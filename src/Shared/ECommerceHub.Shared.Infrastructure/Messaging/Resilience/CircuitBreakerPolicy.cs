using Microsoft.Extensions.Logging;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Resilience;

/// <summary>
/// Configuration for circuit breaker policies
/// </summary>
public class CircuitBreakerConfiguration
{
    /// <summary>
    /// Number of consecutive failures before opening the circuit
    /// </summary>
    public int FailureThreshold { get; set; } = 5;

    /// <summary>
    /// Duration to wait before attempting to close the circuit (in milliseconds)
    /// </summary>
    public int RecoveryTimeoutMilliseconds { get; set; } = 30000;

    /// <summary>
    /// Number of successful calls needed to close the circuit
    /// </summary>
    public int SuccessThreshold { get; set; } = 3;

    /// <summary>
    /// Time window for counting failures (in milliseconds)
    /// </summary>
    public int TimeWindowMilliseconds { get; set; } = 60000;
}

/// <summary>
/// Circuit breaker states
/// </summary>
public enum CircuitBreakerState
{
    Closed,    // Normal operation
    Open,      // Circuit is open, calls are rejected
    HalfOpen   // Testing if service has recovered
}

/// <summary>
/// Circuit breaker implementation for protecting against cascading failures
/// </summary>
public class CircuitBreakerPolicy
{
    private readonly CircuitBreakerConfiguration _configuration;
    private readonly ILogger<CircuitBreakerPolicy> _logger;
    private readonly object _lock = new();

    private CircuitBreakerState _state = CircuitBreakerState.Closed;
    private int _failureCount = 0;
    private int _successCount = 0;
    private DateTime _lastFailureTime = DateTime.MinValue;
    private DateTime _circuitOpenedTime = DateTime.MinValue;

    public CircuitBreakerPolicy(CircuitBreakerConfiguration configuration, ILogger<CircuitBreakerPolicy> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Current state of the circuit breaker
    /// </summary>
    public CircuitBreakerState State
    {
        get
        {
            lock (_lock)
            {
                return _state;
            }
        }
    }

    /// <summary>
    /// Executes an operation through the circuit breaker
    /// </summary>
    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        ThrowIfCircuitOpen();

        try
        {
            var result = await operation();
            OnSuccess();
            return result;
        }
        catch (Exception ex)
        {
            OnFailure(ex);
            throw;
        }
    }

    /// <summary>
    /// Executes an operation through the circuit breaker (void return)
    /// </summary>
    public async Task ExecuteAsync(Func<Task> operation, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync(async () =>
        {
            await operation();
            return true;
        }, cancellationToken);
    }

    /// <summary>
    /// Checks if the circuit should allow the operation to proceed
    /// </summary>
    private void ThrowIfCircuitOpen()
    {
        lock (_lock)
        {
            switch (_state)
            {
                case CircuitBreakerState.Closed:
                    // Check if we need to reset failure count due to time window
                    if (DateTime.UtcNow - _lastFailureTime > TimeSpan.FromMilliseconds(_configuration.TimeWindowMilliseconds))
                    {
                        _failureCount = 0;
                        _logger.LogDebug("Reset failure count due to time window expiration");
                    }
                    return;

                case CircuitBreakerState.Open:
                    // Check if recovery timeout has elapsed
                    if (DateTime.UtcNow - _circuitOpenedTime > TimeSpan.FromMilliseconds(_configuration.RecoveryTimeoutMilliseconds))
                    {
                        _state = CircuitBreakerState.HalfOpen;
                        _successCount = 0;
                        _logger.LogInformation("Circuit breaker moved to HalfOpen state");
                        return;
                    }
                    throw new CircuitBreakerOpenException("Circuit breaker is open");

                case CircuitBreakerState.HalfOpen:
                    return;
            }
        }
    }

    /// <summary>
    /// Handles successful operation execution
    /// </summary>
    private void OnSuccess()
    {
        lock (_lock)
        {
            switch (_state)
            {
                case CircuitBreakerState.Closed:
                    _failureCount = 0;
                    break;

                case CircuitBreakerState.HalfOpen:
                    _successCount++;
                    if (_successCount >= _configuration.SuccessThreshold)
                    {
                        _state = CircuitBreakerState.Closed;
                        _failureCount = 0;
                        _successCount = 0;
                        _logger.LogInformation("Circuit breaker closed after successful recovery");
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// Handles failed operation execution
    /// </summary>
    private void OnFailure(Exception exception)
    {
        lock (_lock)
        {
            _lastFailureTime = DateTime.UtcNow;

            switch (_state)
            {
                case CircuitBreakerState.Closed:
                    _failureCount++;
                    if (_failureCount >= _configuration.FailureThreshold)
                    {
                        _state = CircuitBreakerState.Open;
                        _circuitOpenedTime = DateTime.UtcNow;
                        _logger.LogWarning("Circuit breaker opened after {FailureCount} failures. Last error: {Error}",
                            _failureCount, exception.Message);
                    }
                    break;

                case CircuitBreakerState.HalfOpen:
                    _state = CircuitBreakerState.Open;
                    _circuitOpenedTime = DateTime.UtcNow;
                    _successCount = 0;
                    _logger.LogWarning("Circuit breaker returned to Open state due to failure during recovery: {Error}",
                        exception.Message);
                    break;
            }
        }
    }

    /// <summary>
    /// Gets circuit breaker statistics
    /// </summary>
    public CircuitBreakerStatistics GetStatistics()
    {
        lock (_lock)
        {
            return new CircuitBreakerStatistics
            {
                State = _state,
                FailureCount = _failureCount,
                SuccessCount = _successCount,
                LastFailureTime = _lastFailureTime,
                CircuitOpenedTime = _circuitOpenedTime
            };
        }
    }
}

/// <summary>
/// Exception thrown when circuit breaker is open
/// </summary>
public class CircuitBreakerOpenException : Exception
{
    public CircuitBreakerOpenException(string message) : base(message) { }

    public CircuitBreakerOpenException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Circuit breaker statistics
/// </summary>
public class CircuitBreakerStatistics
{
    public CircuitBreakerState State { get; set; }
    public int FailureCount { get; set; }
    public int SuccessCount { get; set; }
    public DateTime LastFailureTime { get; set; }
    public DateTime CircuitOpenedTime { get; set; }
}