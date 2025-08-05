using System.Reflection;
using ECommerceHub.StockService.Application.Extensions;
using ECommerceHub.StockService.Infrastructure.Extensions;
using ECommerceHub.StockService.Infrastructure.Persistence;
using ECommerceHub.StockService.Infrastructure.Messaging.Services;
using ECommerceHub.Shared.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Prometheus;
using Serilog;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/stock-service-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Starting Stock Service");

    var builder = WebApplication.CreateBuilder(args);

    // Use Serilog
    builder.Host.UseSerilog();

    // Add services to the container
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() 
        { 
            Title = "Stock Service API", 
            Version = "v1",
            Description = "Stock management and inventory tracking service"
        });
        
        // Include XML comments if available
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            c.IncludeXmlComments(xmlPath);
        }
    });

    // Add health checks
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<StockDbContext>();
    
    // Add RabbitMQ messaging services
    ECommerceHub.Shared.Infrastructure.Extensions.MessagingServiceCollectionExtensions.AddRabbitMqMessaging(builder.Services, builder.Configuration);
    builder.Services.AddRabbitMqHealthChecks();
    
    // Add Stock Service specific messaging
    builder.Services.AddStockMessaging();

    // Add CORS
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
    });

    // Add application services
    builder.Services.AddApplicationServices();
    builder.Services.AddStockInfrastructure(builder.Configuration);
    
    // Add Prometheus metrics
    builder.Services.AddSingleton(Metrics.DefaultRegistry);

    var app = builder.Build();

    // Apply migrations on startup
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<StockDbContext>();
        Log.Information("Applying database migrations...");
        await dbContext.Database.MigrateAsync();
        Log.Information("Database migrations applied successfully");
    }
    
    // Initialize RabbitMQ topology
    try
    {
        await app.Services.InitializeRabbitMqTopologyAsync();
        Log.Information("RabbitMQ topology initialized successfully");
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "Failed to initialize RabbitMQ topology, will retry during runtime");
        // Don't fail startup if RabbitMQ is not available
    }

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Stock Service API V1");
        });
    }

    app.UseHttpsRedirection();
    app.UseCors("AllowAll");
    
    // Add Prometheus HTTP metrics middleware
    app.UseHttpMetrics();

    app.UseAuthorization();

    app.MapControllers();
    
    // Map Prometheus metrics endpoint
    app.MapMetrics();

    // Map health check endpoints
    app.MapHealthChecks("/health");

    Log.Information("Stock Service started successfully");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Stock Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}