using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Infrastructure.Persistence;
using ECommerceHub.StockService.Infrastructure.Persistence.Repositories;
using ECommerceHub.StockService.Infrastructure.Services;
using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.Extensions;

/// <summary>
/// Service collection extensions for Stock Service Infrastructure
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Stock Service infrastructure services
    /// </summary>
    public static IServiceCollection AddStockInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<StockDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("StockDatabase");
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException("StockDatabase connection string is not configured");
            }

            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(StockDbContext).Assembly.FullName);
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
            });

            // Enable sensitive data logging in development
            if (configuration.GetValue<bool>("Logging:EnableSensitiveDataLogging"))
            {
                options.EnableSensitiveDataLogging();
            }

            // Enable detailed errors in development
            if (configuration.GetValue<bool>("Logging:EnableDetailedErrors"))
            {
                options.EnableDetailedErrors();
            }
        });

        // Register DbContext as base type for repositories
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<StockDbContext>());

        // Add Redis for distributed locking
        var redisConnectionString = configuration.GetConnectionString("Redis") ?? "redis:6379";
        services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(provider =>
        {
            return StackExchange.Redis.ConnectionMultiplexer.Connect(redisConnectionString);
        });

        // Add Stock Service
        services.AddScoped<IStockService, Services.StockService>();
        
        // Add Distributed Lock Service
        services.AddSingleton<IDistributedLockService, Services.DistributedLockService>();

        // Add repositories
        services.AddScoped<IRepository<Product>, Repository<Product>>();
        services.AddScoped<IRepository<Warehouse>, Repository<Warehouse>>();
        services.AddScoped<IStockItemRepository, StockItemRepository>();
        services.AddScoped<IRepository<StockMovement>, Repository<StockMovement>>();

        // Add Unit of Work
        services.AddScoped<IStockUnitOfWork>(provider =>
        {
            var context = provider.GetRequiredService<StockDbContext>();
            var logger = provider.GetRequiredService<ILogger<IStockUnitOfWork>>();
            
            return new StockUnitOfWork(
                context,
                logger,
                provider.GetRequiredService<IRepository<Product>>(),
                provider.GetRequiredService<IRepository<Warehouse>>(),
                provider.GetRequiredService<IStockItemRepository>(),
                provider.GetRequiredService<IRepository<StockMovement>>());
        });

        // Add health checks
        services.AddHealthChecks()
            .AddDbContextCheck<StockDbContext>("stock-database");

        return services;
    }

    /// <summary>
    /// Ensures the database is created and migrations are applied
    /// </summary>
    public static async Task EnsureStockDatabaseAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<StockDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<StockDbContext>>();

        try
        {
            logger.LogInformation("Ensuring Stock database is created and up to date");
            await context.Database.MigrateAsync();
            logger.LogInformation("Stock database is ready");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while migrating the Stock database");
            throw;
        }
    }
}

/// <summary>
/// Simplified Unit of Work implementation for Stock Service
/// </summary>
public class StockUnitOfWork : IStockUnitOfWork
{
    private readonly StockDbContext _context;
    private readonly ILogger<IStockUnitOfWork> _logger;
    private bool _disposed = false;

    public StockUnitOfWork(
        StockDbContext context,
        ILogger<IStockUnitOfWork> logger,
        IRepository<Product> products,
        IRepository<Warehouse> warehouses,
        IStockItemRepository stockItems,
        IRepository<StockMovement> stockMovements)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        Products = products ?? throw new ArgumentNullException(nameof(products));
        Warehouses = warehouses ?? throw new ArgumentNullException(nameof(warehouses));
        StockItems = stockItems ?? throw new ArgumentNullException(nameof(stockItems));
        StockMovements = stockMovements ?? throw new ArgumentNullException(nameof(stockMovements));
    }

    public IRepository<Product> Products { get; }
    public IRepository<Warehouse> Warehouses { get; }
    public IStockItemRepository StockItems { get; }
    public IRepository<StockMovement> StockMovements { get; }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Saving changes to Stock database");
            var result = await _context.SaveChangesAsync(cancellationToken);
            _logger.LogDebug("Successfully saved {Count} changes to Stock database", result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while saving changes to Stock database");
            throw;
        }
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Beginning Stock database transaction");
        await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Committing Stock database transaction");
        await _context.Database.CommitTransactionAsync(cancellationToken);
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Rolling back Stock database transaction");
        await _context.Database.RollbackTransactionAsync();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _context?.Dispose();
            _disposed = true;
        }
    }
}