using ECommerceHub.OrderService.Infrastructure.Persistence.Repositories;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.OrderService.Infrastructure.Persistence;

/// <summary>
/// Unit of Work implementation for Order Service
/// </summary>
public class OrderUnitOfWork : IOrderUnitOfWork
{
    private readonly OrderDbContext _context;
    private readonly ILogger<OrderUnitOfWork> _logger;
    private readonly Lazy<IOrderRepository> _orderRepository;
    private readonly Lazy<IOrderItemRepository> _orderItemRepository;
    private IDbContextTransaction? _transaction;
    private bool _disposed = false;

    public OrderUnitOfWork(
        OrderDbContext context,
        ILogger<OrderUnitOfWork> logger,
        ILogger<Repository<Domain.Entities.Order>> orderRepoLogger,
        ILogger<Repository<Domain.Entities.OrderItem>> orderItemRepoLogger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _orderRepository = new Lazy<IOrderRepository>(() => new OrderRepository(_context, orderRepoLogger));
        _orderItemRepository = new Lazy<IOrderItemRepository>(() => new OrderItemRepository(_context, orderItemRepoLogger));
    }

    public IOrderRepository Orders => _orderRepository.Value;
    public IOrderItemRepository OrderItems => _orderItemRepository.Value;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Saving changes to database");
            var result = await _context.SaveChangesAsync(cancellationToken);
            _logger.LogDebug("Successfully saved {Count} changes to database", result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while saving changes to database");
            throw;
        }
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            throw new InvalidOperationException("A transaction is already in progress");
        }

        _logger.LogDebug("Beginning database transaction");
        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        _logger.LogDebug("Database transaction started successfully");
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            throw new InvalidOperationException("No transaction is in progress");
        }

        try
        {
            _logger.LogDebug("Committing database transaction");
            await _transaction.CommitAsync(cancellationToken);
            _logger.LogDebug("Database transaction committed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while committing transaction");
            await RollbackTransactionAsync(cancellationToken);
            throw;
        }
        finally
        {
            await DisposeTransactionAsync();
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            return;
        }

        try
        {
            _logger.LogDebug("Rolling back database transaction");
            await _transaction.RollbackAsync(cancellationToken);
            _logger.LogDebug("Database transaction rolled back successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while rolling back transaction");
            throw;
        }
        finally
        {
            await DisposeTransactionAsync();
        }
    }

    private async Task DisposeTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            if (_transaction != null)
            {
                _transaction.Dispose();
                _transaction = null;
            }

            _context?.Dispose();
            _disposed = true;
        }
    }
}