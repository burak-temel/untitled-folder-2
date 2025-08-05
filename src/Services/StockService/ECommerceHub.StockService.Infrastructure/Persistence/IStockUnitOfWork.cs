using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Infrastructure.Persistence.Repositories;
using ECommerceHub.Shared.Infrastructure.Persistence;

namespace ECommerceHub.StockService.Infrastructure.Persistence;

/// <summary>
/// Unit of Work interface for Stock Service
/// </summary>
public interface IStockUnitOfWork : IDisposable
{
    /// <summary>
    /// Product repository
    /// </summary>
    IRepository<Product> Products { get; }

    /// <summary>
    /// Warehouse repository
    /// </summary>
    IRepository<Warehouse> Warehouses { get; }

    /// <summary>
    /// Stock item repository with specialized operations
    /// </summary>
    IStockItemRepository StockItems { get; }

    /// <summary>
    /// Stock movement repository
    /// </summary>
    IRepository<StockMovement> StockMovements { get; }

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