using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ECommerceHub.Shared.Infrastructure.Persistence;
using System.IO;

namespace ECommerceHub.OrderService.Infrastructure.Persistence;

/// <summary>
/// Design time factory for creating OrderDbContext
/// Used by EF Core tools for migrations
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrderDbContext>
{
    public OrderDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var optionsBuilder = new DbContextOptionsBuilder<OrderDbContext>();
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Host=localhost;Database=orderdb;Username=postgres;Password=postgres";
        
        optionsBuilder.UseNpgsql(connectionString);

        // Create a logger for the base class
        var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        var logger = loggerFactory.CreateLogger<BaseDbContext>();

        return new OrderDbContext(optionsBuilder.Options, logger);
    }
}