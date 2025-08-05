using ECommerceHub.Shared.Common.Models;
using ECommerceHub.Shared.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace ECommerceHub.Shared.Infrastructure.Persistence;

/// <summary>
/// Generic repository implementation using Entity Framework Core
/// </summary>
/// <typeparam name="TEntity">Entity type</typeparam>
public class Repository<TEntity> : IRepository<TEntity> where TEntity : BaseEntity
{
    protected readonly DbContext Context;
    protected readonly DbSet<TEntity> DbSet;
    protected readonly ILogger<Repository<TEntity>> Logger;

    public Repository(DbContext context, ILogger<Repository<TEntity>> logger)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        DbSet = context.Set<TEntity>();
    }

    public virtual async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting {EntityType} with ID {Id}", typeof(TEntity).Name, id);
        return await DbSet.FindAsync(new object[] { id }, cancellationToken);
    }

    public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting all {EntityType} entities", typeof(TEntity).Name);
        return await DbSet.ToListAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Finding {EntityType} entities with predicate", typeof(TEntity).Name);
        return await DbSet.Where(predicate).ToListAsync(cancellationToken);
    }

    public virtual async Task<TEntity?> FindOneAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Finding single {EntityType} entity with predicate", typeof(TEntity).Name);
        return await DbSet.FirstOrDefaultAsync(predicate, cancellationToken);
    }

    public virtual async Task<PagedResult<TEntity>> GetPagedAsync(PaginationParameters parameters, CancellationToken cancellationToken = default)
    {
        return await GetPagedAsync(null, parameters, cancellationToken);
    }

    public virtual async Task<PagedResult<TEntity>> GetPagedAsync(Expression<Func<TEntity, bool>>? predicate, PaginationParameters parameters, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting paged {EntityType} entities (page {PageNumber}, size {PageSize})", 
            typeof(TEntity).Name, parameters.PageNumber, parameters.PageSize);

        var query = DbSet.AsQueryable();

        // Apply predicate filter
        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        // Apply search filter if provided
        if (!string.IsNullOrWhiteSpace(parameters.SearchTerm))
        {
            query = ApplySearchFilter(query, parameters.SearchTerm);
        }

        // Apply sorting
        if (!string.IsNullOrWhiteSpace(parameters.SortBy))
        {
            query = ApplySorting(query, parameters.SortBy, parameters.SortDescending);
        }
        else
        {
            // Default sorting by CreatedAt descending
            query = query.OrderByDescending(x => x.CreatedAt);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((parameters.PageNumber - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TEntity>(items, totalCount, parameters.PageNumber, parameters.PageSize);
    }

    public virtual async Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Checking existence of {EntityType} with predicate", typeof(TEntity).Name);
        return await DbSet.AnyAsync(predicate, cancellationToken);
    }

    public virtual async Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Counting {EntityType} entities", typeof(TEntity).Name);
        
        if (predicate == null)
            return await DbSet.CountAsync(cancellationToken);
        
        return await DbSet.CountAsync(predicate, cancellationToken);
    }

    public virtual async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Adding {EntityType} entity with ID {Id}", typeof(TEntity).Name, entity.Id);
        
        var entry = await DbSet.AddAsync(entity, cancellationToken);
        return entry.Entity;
    }

    public virtual async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        var entityList = entities.ToList();
        Logger.LogDebug("Adding {Count} {EntityType} entities", entityList.Count, typeof(TEntity).Name);
        
        await DbSet.AddRangeAsync(entityList, cancellationToken);
    }

    public virtual Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Updating {EntityType} entity with ID {Id}", typeof(TEntity).Name, entity.Id);
        
        entity.UpdateTimestamp();
        var entry = DbSet.Update(entity);
        return Task.FromResult(entry.Entity);
    }

    public virtual Task UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        var entityList = entities.ToList();
        Logger.LogDebug("Updating {Count} {EntityType} entities", entityList.Count, typeof(TEntity).Name);
        
        foreach (var entity in entityList)
        {
            entity.UpdateTimestamp();
        }
        
        DbSet.UpdateRange(entityList);
        return Task.CompletedTask;
    }

    public virtual Task RemoveAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Removing {EntityType} entity with ID {Id}", typeof(TEntity).Name, entity.Id);
        
        DbSet.Remove(entity);
        return Task.CompletedTask;
    }

    public virtual async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Removing {EntityType} entity with ID {Id}", typeof(TEntity).Name, id);
        
        var entity = await GetByIdAsync(id, cancellationToken);
        if (entity != null)
        {
            DbSet.Remove(entity);
        }
    }

    public virtual Task RemoveRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        var entityList = entities.ToList();
        Logger.LogDebug("Removing {Count} {EntityType} entities", entityList.Count, typeof(TEntity).Name);
        
        DbSet.RemoveRange(entityList);
        return Task.CompletedTask;
    }

    public virtual async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Saving changes for {EntityType}", typeof(TEntity).Name);
        return await Context.SaveChangesAsync(cancellationToken);
    }

    protected virtual IQueryable<TEntity> ApplySearchFilter(IQueryable<TEntity> query, string searchTerm)
    {
        // Override in derived classes to implement entity-specific search logic
        return query;
    }

    protected virtual IQueryable<TEntity> ApplySorting(IQueryable<TEntity> query, string sortBy, bool sortDescending)
    {
        // Default sorting by CreatedAt if property doesn't exist
        try
        {
            var property = typeof(TEntity).GetProperty(sortBy);
            if (property == null)
            {
                return sortDescending 
                    ? query.OrderByDescending(x => x.CreatedAt)
                    : query.OrderBy(x => x.CreatedAt);
            }

            var parameter = Expression.Parameter(typeof(TEntity), "x");
            var propertyExpression = Expression.Property(parameter, property);
            var lambda = Expression.Lambda(propertyExpression, parameter);

            var methodName = sortDescending ? "OrderByDescending" : "OrderBy";
            var orderByExpression = Expression.Call(
                typeof(Queryable),
                methodName,
                new[] { typeof(TEntity), property.PropertyType },
                query.Expression,
                lambda);

            return query.Provider.CreateQuery<TEntity>(orderByExpression);
        }
        catch
        {
            // Fall back to default sorting
            return sortDescending 
                ? query.OrderByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.CreatedAt);
        }
    }
}