using ECommerceHub.StockService.Application.Interfaces;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ECommerceHub.StockService.Infrastructure.Services;

public class DistributedLockService : IDistributedLockService
{
    private readonly IDatabase _database;
    private readonly ILogger<DistributedLockService> _logger;
    private const string LockKeyPrefix = "stock_lock:";

    public DistributedLockService(IConnectionMultiplexer redis, ILogger<DistributedLockService> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<IDistributedLock?> AcquireLockAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan wait = default,
        TimeSpan retry = default,
        CancellationToken cancellationToken = default)
    {
        var lockKey = GetLockKey(resource);
        var lockId = Guid.NewGuid().ToString();
        var retryInterval = retry == default ? TimeSpan.FromMilliseconds(100) : retry;
        var waitTime = wait == default ? TimeSpan.FromSeconds(10) : wait;
        var endTime = DateTime.UtcNow.Add(waitTime);

        _logger.LogDebug("Attempting to acquire lock for resource '{Resource}' with expiry {Expiry}", resource, expiry);

        while (DateTime.UtcNow < endTime && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                var acquired = await _database.StringSetAsync(lockKey, lockId, expiry, When.NotExists);
                if (acquired)
                {
                    _logger.LogDebug("Successfully acquired lock for resource '{Resource}' with lockId '{LockId}'", resource, lockId);
                    return new RedisDistributedLock(_database, lockKey, lockId, resource, _logger);
                }

                // Wait before retry
                await Task.Delay(retryInterval, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error acquiring lock for resource '{Resource}'", resource);
                throw;
            }
        }

        if (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("Lock acquisition cancelled for resource '{Resource}'", resource);
            return null;
        }

        _logger.LogWarning("Failed to acquire lock for resource '{Resource}' within {WaitTime}", resource, waitTime);
        return null;
    }

    public async Task ExecuteWithLockAsync(
        string resource,
        Func<Task> action,
        TimeSpan expiry,
        TimeSpan wait = default,
        TimeSpan retry = default,
        CancellationToken cancellationToken = default)
    {
        using var lockHandle = await AcquireLockAsync(resource, expiry, wait, retry, cancellationToken);
        if (lockHandle == null)
        {
            throw new InvalidOperationException($"Failed to acquire lock for resource '{resource}'");
        }

        await action();
    }

    public async Task<T> ExecuteWithLockAsync<T>(
        string resource,
        Func<Task<T>> func,
        TimeSpan expiry,
        TimeSpan wait = default,
        TimeSpan retry = default,
        CancellationToken cancellationToken = default)
    {
        using var lockHandle = await AcquireLockAsync(resource, expiry, wait, retry, cancellationToken);
        if (lockHandle == null)
        {
            throw new InvalidOperationException($"Failed to acquire lock for resource '{resource}'");
        }

        return await func();
    }

    private static string GetLockKey(string resource)
    {
        return $"{LockKeyPrefix}{resource}";
    }
}

internal class RedisDistributedLock : IDistributedLock
{
    private readonly IDatabase _database;
    private readonly string _lockKey;
    private readonly ILogger _logger;
    private bool _disposed;

    public RedisDistributedLock(IDatabase database, string lockKey, string lockId, string resource, ILogger logger)
    {
        _database = database;
        _lockKey = lockKey;
        LockId = lockId;
        Resource = resource;
        _logger = logger;
        IsAcquired = true;
    }

    public string Resource { get; }
    public string LockId { get; }
    public bool IsAcquired { get; private set; }

    public async Task<bool> ExtendAsync(TimeSpan expiry, CancellationToken cancellationToken = default)
    {
        if (_disposed || !IsAcquired)
            return false;

        try
        {
            const string script = @"
                if redis.call('get', KEYS[1]) == ARGV[1] then
                    return redis.call('expire', KEYS[1], ARGV[2])
                else
                    return 0
                end";

            var result = await _database.ScriptEvaluateAsync(script, new RedisKey[] { _lockKey }, new RedisValue[] { LockId, (int)expiry.TotalSeconds });
            var extended = result.ToString() == "1";

            if (extended)
            {
                _logger.LogDebug("Extended lock for resource '{Resource}' with lockId '{LockId}' by {Expiry}", Resource, LockId, expiry);
            }
            else
            {
                _logger.LogWarning("Failed to extend lock for resource '{Resource}' with lockId '{LockId}' - lock may have expired", Resource, LockId);
                IsAcquired = false;
            }

            return extended;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extending lock for resource '{Resource}' with lockId '{LockId}'", Resource, LockId);
            IsAcquired = false;
            return false;
        }
    }

    public async Task ReleaseAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed || !IsAcquired)
            return;

        try
        {
            const string script = @"
                if redis.call('get', KEYS[1]) == ARGV[1] then
                    return redis.call('del', KEYS[1])
                else
                    return 0
                end";

            var result = await _database.ScriptEvaluateAsync(script, new RedisKey[] { _lockKey }, new RedisValue[] { LockId });
            var released = result.ToString() == "1";

            if (released)
            {
                _logger.LogDebug("Released lock for resource '{Resource}' with lockId '{LockId}'", Resource, LockId);
            }
            else
            {
                _logger.LogWarning("Failed to release lock for resource '{Resource}' with lockId '{LockId}' - lock may have already expired", Resource, LockId);
            }

            IsAcquired = false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error releasing lock for resource '{Resource}' with lockId '{LockId}'", Resource, LockId);
            IsAcquired = false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        
        if (IsAcquired)
        {
            // Use fire-and-forget for disposal to avoid blocking
            _ = Task.Run(async () =>
            {
                try
                {
                    await ReleaseAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error releasing lock during disposal for resource '{Resource}' with lockId '{LockId}'", Resource, LockId);
                }
            });
        }
    }
}