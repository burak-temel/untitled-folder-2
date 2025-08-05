namespace ECommerceHub.StockService.Application.Interfaces;

public interface IDistributedLockService
{
    /// <summary>
    /// Acquires a distributed lock for the specified resource
    /// </summary>
    /// <param name="resource">The resource identifier to lock</param>
    /// <param name="expiry">Lock expiration time</param>
    /// <param name="wait">Time to wait for lock acquisition</param>
    /// <param name="retry">Retry interval</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Lock handle if successful, null if failed to acquire</returns>
    Task<IDistributedLock?> AcquireLockAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan wait = default,
        TimeSpan retry = default,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an action with a distributed lock
    /// </summary>
    /// <param name="resource">The resource identifier to lock</param>
    /// <param name="action">Action to execute</param>
    /// <param name="expiry">Lock expiration time</param>
    /// <param name="wait">Time to wait for lock acquisition</param>
    /// <param name="retry">Retry interval</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task ExecuteWithLockAsync(
        string resource,
        Func<Task> action,
        TimeSpan expiry,
        TimeSpan wait = default,
        TimeSpan retry = default,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a function with a distributed lock and returns the result
    /// </summary>
    /// <typeparam name="T">Return type</typeparam>
    /// <param name="resource">The resource identifier to lock</param>
    /// <param name="func">Function to execute</param>
    /// <param name="expiry">Lock expiration time</param>
    /// <param name="wait">Time to wait for lock acquisition</param>
    /// <param name="retry">Retry interval</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Result of the function</returns>
    Task<T> ExecuteWithLockAsync<T>(
        string resource,
        Func<Task<T>> func,
        TimeSpan expiry,
        TimeSpan wait = default,
        TimeSpan retry = default,
        CancellationToken cancellationToken = default);
}

public interface IDistributedLock : IDisposable
{
    /// <summary>
    /// The resource that is locked
    /// </summary>
    string Resource { get; }

    /// <summary>
    /// Lock identifier
    /// </summary>
    string LockId { get; }

    /// <summary>
    /// Whether the lock is still valid
    /// </summary>
    bool IsAcquired { get; }

    /// <summary>
    /// Extends the lock expiration time
    /// </summary>
    /// <param name="expiry">New expiration time</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task<bool> ExtendAsync(TimeSpan expiry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases the lock
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    Task ReleaseAsync(CancellationToken cancellationToken = default);
}