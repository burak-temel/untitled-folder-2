using Microsoft.Extensions.Logging;
using System.Net.Sockets;

namespace ECommerceHub.Shared.Infrastructure.Messaging.Resilience;

/// <summary>
/// Configuration for retry policies
/// </summary>
public class RetryPolicyConfiguration
{
    /// <summary>
    /// Maximum number of retry attempts
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Initial delay between retries in milliseconds
    /// </summary>
    public int InitialDelayMilliseconds { get; set; } = 1000;

    /// <summary>
    /// Maximum delay between retries in milliseconds
    /// </summary>
    public int MaxDelayMilliseconds { get; set; } = 30000;

    /// <summary>
    /// Exponential backoff multiplier
    /// </summary>
    public double BackoffMultiplier { get; set; } = 2.0;

    /// <summary>
    /// Jitter factor to add randomness (0.0 to 1.0)
    /// </summary>
    public double JitterFactor { get; set; } = 0.1;

    /// <summary>
    /// Whether to enable exponential backoff
    /// </summary>
    public bool UseExponentialBackoff { get; set; } = true;
}

/// <summary>
/// Retry policy implementation with exponential backoff and jitter
/// </summary>
public class RetryPolicy
{
    private readonly RetryPolicyConfiguration _configuration;
    private readonly ILogger<RetryPolicy> _logger;
    private readonly Random _random = new();

    public RetryPolicy(RetryPolicyConfiguration configuration, ILogger<RetryPolicy> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Executes an operation with retry logic
    /// </summary>
    public async Task<T> ExecuteAsync<T>(
        Func<Task<T>> operation,
        Func<Exception, bool>? shouldRetry = null,
        CancellationToken cancellationToken = default)
    {
        var attempt = 0;
        Exception? lastException = null;

        while (attempt < _configuration.MaxRetryAttempts)
        {
            try
            {
                attempt++;
                _logger.LogDebug("Executing operation, attempt {Attempt} of {MaxAttempts}", attempt, _configuration.MaxRetryAttempts);
                
                return await operation();
            }
            catch (Exception ex) when (attempt < _configuration.MaxRetryAttempts)
            {
                lastException = ex;

                // Check if we should retry this exception
                if (shouldRetry != null && !shouldRetry(ex))
                {
                    _logger.LogWarning("Operation failed with non-retryable exception: {Exception}", ex.Message);
                    throw;
                }

                var delay = CalculateDelay(attempt);
                
                _logger.LogWarning("Operation failed on attempt {Attempt}. Retrying in {Delay}ms. Error: {Error}", 
                    attempt, delay, ex.Message);

                await Task.Delay(delay, cancellationToken);
            }
        }

        _logger.LogError("Operation failed after {MaxAttempts} attempts. Last error: {Error}", 
            _configuration.MaxRetryAttempts, lastException?.Message);
        
        throw lastException ?? new InvalidOperationException("Operation failed without exception details");
    }

    /// <summary>
    /// Executes an operation with retry logic (void return)
    /// </summary>
    public async Task ExecuteAsync(
        Func<Task> operation,
        Func<Exception, bool>? shouldRetry = null,
        CancellationToken cancellationToken = default)
    {
        await ExecuteAsync(async () =>
        {
            await operation();
            return true;
        }, shouldRetry, cancellationToken);
    }

    /// <summary>
    /// Calculates the delay for the next retry attempt
    /// </summary>
    private int CalculateDelay(int attempt)
    {
        int delay;

        if (_configuration.UseExponentialBackoff)
        {
            // Exponential backoff: delay = initial * (multiplier ^ (attempt - 1))
            delay = (int)(_configuration.InitialDelayMilliseconds * Math.Pow(_configuration.BackoffMultiplier, attempt - 1));
        }
        else
        {
            // Linear backoff
            delay = _configuration.InitialDelayMilliseconds * attempt;
        }

        // Apply maximum delay limit
        delay = Math.Min(delay, _configuration.MaxDelayMilliseconds);

        // Add jitter to prevent thundering herd
        if (_configuration.JitterFactor > 0)
        {
            var jitter = (int)(delay * _configuration.JitterFactor * _random.NextDouble());
            delay += _random.Next(-jitter, jitter + 1);
        }

        return Math.Max(delay, 0);
    }

    /// <summary>
    /// Determines if an exception is retryable based on common patterns
    /// </summary>
    public static bool IsRetryableException(Exception exception)
    {
        return exception switch
        {
            TimeoutException => true,
            TaskCanceledException => true,
            HttpRequestException => true,
            SocketException => true,
            InvalidOperationException ex when ex.Message.Contains("connection") => true,
            InvalidOperationException ex when ex.Message.Contains("timeout") => true,
            RabbitMQ.Client.Exceptions.BrokerUnreachableException => true,
            RabbitMQ.Client.Exceptions.ConnectFailureException => true,
            RabbitMQ.Client.Exceptions.OperationInterruptedException => true,
            _ => false
        };
    }
}