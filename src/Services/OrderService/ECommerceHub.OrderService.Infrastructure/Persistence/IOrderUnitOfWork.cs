using ECommerceHub.OrderService.Infrastructure.Persistence.Repositories;

namespace ECommerceHub.OrderService.Infrastructure.Persistence;

/// <summary>
/// Unit of Work interface for Order Service
/// </summary>
public interface IOrderUnitOfWork : IDisposable
{
    /// <summary>
    /// Order repository
    /// </summary>
    IOrderRepository Orders { get; }

    /// <summary>
    /// Order item repository
    /// </summary>
    IOrderItemRepository OrderItems { get; }

    /// <summary>
    /// Saves all changes made within the unit of work
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a database transaction
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits the current transaction
    /// </summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rolls back the current transaction
    /// </summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}