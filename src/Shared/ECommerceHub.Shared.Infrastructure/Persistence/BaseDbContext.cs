using ECommerceHub.Shared.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.Shared.Infrastructure.Persistence;

/// <summary>
/// Base database context with common functionality
/// </summary>
public abstract class BaseDbContext : DbContext
{
    private readonly ILogger<BaseDbContext> _logger;

    protected BaseDbContext(DbContextOptions options, ILogger<BaseDbContext> logger) : base(options)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply common configurations
        ApplyCommonEntityConfigurations(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Update timestamps and audit fields before saving
        UpdateAuditFields();

        try
        {
            var result = await base.SaveChangesAsync(cancellationToken);
            _logger.LogDebug("Saved {Count} changes to database", result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving changes to database");
            throw;
        }
    }

    public override int SaveChanges()
    {
        UpdateAuditFields();

        try
        {
            var result = base.SaveChanges();
            _logger.LogDebug("Saved {Count} changes to database", result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving changes to database");
            throw;
        }
    }

    private void UpdateAuditFields()
    {
        var entries = ChangeTracker.Entries<BaseEntity>();
        var currentUser = GetCurrentUser(); // Override this method in derived classes

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    entry.Entity.CreatedBy = currentUser;
                    entry.Entity.UpdatedBy = currentUser;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdateTimestamp();
                    entry.Entity.UpdatedBy = currentUser;
                    break;
            }
        }
    }

    /// <summary>
    /// Override this method in derived classes to provide current user context
    /// </summary>
    protected virtual string? GetCurrentUser()
    {
        return null;
    }

    private static void ApplyCommonEntityConfigurations(ModelBuilder modelBuilder)
    {
        // Configure all entities inheriting from BaseEntity
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                // Configure primary key
                modelBuilder.Entity(entityType.ClrType)
                    .HasKey(nameof(BaseEntity.Id));

                // Configure timestamps
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.CreatedAt))
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .ValueGeneratedOnAdd();

                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.UpdatedAt))
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .ValueGeneratedOnAddOrUpdate();

                // Configure audit fields
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.CreatedBy))
                    .HasMaxLength(100);

                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.UpdatedBy))
                    .HasMaxLength(100);

                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.DeletedBy))
                    .HasMaxLength(100);

                // Configure soft delete
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.IsDeleted))
                    .HasDefaultValue(false);

                // Configure concurrency token
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.Version))
                    .IsRowVersion();

                // Add indexes for common queries
                modelBuilder.Entity(entityType.ClrType)
                    .HasIndex(nameof(BaseEntity.CreatedAt))
                    .HasDatabaseName($"IX_{entityType.ClrType.Name}_{nameof(BaseEntity.CreatedAt)}");

                modelBuilder.Entity(entityType.ClrType)
                    .HasIndex(nameof(BaseEntity.IsDeleted))
                    .HasDatabaseName($"IX_{entityType.ClrType.Name}_{nameof(BaseEntity.IsDeleted)}");
            }
        }
    }
}