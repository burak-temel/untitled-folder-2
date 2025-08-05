using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceHub.Tests.Shared.Utilities;

/// <summary>
/// Utilities for database testing
/// </summary>
public static class DatabaseTestUtilities
{
    /// <summary>
    /// Creates an in-memory database context for testing
    /// </summary>
    public static TContext CreateInMemoryDbContext<TContext>(string databaseName) 
        where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>()
            .UseInMemoryDatabase(databaseName: databaseName)
            .EnableSensitiveDataLogging()
            .Options;

        return (TContext)Activator.CreateInstance(typeof(TContext), options)!;
    }

    /// <summary>
    /// Creates a PostgreSQL database context for integration testing
    /// </summary>
    public static TContext CreatePostgreSqlDbContext<TContext>(string connectionString) 
        where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>()
            .UseNpgsql(connectionString)
            .EnableSensitiveDataLogging()
            .Options;

        return (TContext)Activator.CreateInstance(typeof(TContext), options)!;
    }

    /// <summary>
    /// Ensures database is created and seeded for testing
    /// </summary>
    public static async Task EnsureDatabaseCreatedAsync<TContext>(TContext context) 
        where TContext : DbContext
    {
        await context.Database.EnsureCreatedAsync();
        
        // Run any pending migrations if using real database
        if (!context.Database.IsInMemory())
        {
            await context.Database.MigrateAsync();
        }
    }

    /// <summary>
    /// Cleans up test data from database
    /// </summary>
    public static async Task CleanupDatabaseAsync<TContext>(TContext context) 
        where TContext : DbContext
    {
        if (context.Database.IsInMemory())
        {
            await context.Database.EnsureDeletedAsync();
        }
        else
        {
            // Clean up test data for real databases
            var tableNames = context.Model.GetEntityTypes()
                .Select(t => t.GetTableName())
                .Where(name => !string.IsNullOrEmpty(name))
                .ToList();

            foreach (var tableName in tableNames)
            {
                await context.Database.ExecuteSqlRawAsync($"DELETE FROM \"{tableName}\"");
            }
        }
    }

    /// <summary>
    /// Seeds test data into the database
    /// </summary>
    public static async Task SeedTestDataAsync<TContext>(TContext context, params object[] entities) 
        where TContext : DbContext
    {
        foreach (var entity in entities)
        {
            context.Add(entity);
        }
        
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Executes a test scenario with database cleanup
    /// </summary>
    public static async Task<TResult> ExecuteWithCleanupAsync<TContext, TResult>(
        TContext context,
        Func<TContext, Task<TResult>> testAction) 
        where TContext : DbContext
    {
        try
        {
            return await testAction(context);
        }
        finally
        {
            await CleanupDatabaseAsync(context);
        }
    }

    /// <summary>
    /// Executes a test scenario with database cleanup (void return)
    /// </summary>
    public static async Task ExecuteWithCleanupAsync<TContext>(
        TContext context,
        Func<TContext, Task> testAction) 
        where TContext : DbContext
    {
        try
        {
            await testAction(context);
        }
        finally
        {
            await CleanupDatabaseAsync(context);
        }
    }
}