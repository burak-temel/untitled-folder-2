using System.Reflection;
using ECommerceHub.OrderService.API.Middleware;
using ECommerceHub.OrderService.Application.Extensions;
using ECommerceHub.OrderService.Application.Handlers.Events;
using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.OrderService.Infrastructure.Extensions;
using ECommerceHub.OrderService.Infrastructure.Persistence;
using ECommerceHub.Shared.Infrastructure.Extensions;
using ECommerceHub.Shared.Infrastructure.Messaging;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Prometheus;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers(options =>
{
    options.SuppressAsyncSuffixInActionNames = false;
});

// Add API versioning
builder.Services.AddApiVersioning(options =>
{
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.ApiVersionReader = new MediaTypeApiVersionReader();
});

builder.Services.AddVersionedApiExplorer(setup =>
{
    setup.GroupNameFormat = "'v'VVV";
    setup.SubstituteApiVersionInUrl = true;
});

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "Order Service API", 
        Version = "v1",
        Description = "A comprehensive Order Service API for e-commerce platform",
        Contact = new OpenApiContact
        {
            Name = "Order Service Team",
            Email = "orders@ecommercehub.com"
        }
    });

    // Include XML comments
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }

    // Add correlation ID header
    c.AddSecurityDefinition("CorrelationId", new OpenApiSecurityScheme
    {
        Description = "Correlation ID for request tracking",
        Name = "X-Correlation-ID",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "ApiKeyScheme"
    });

    // Add example responses
    c.EnableAnnotations();
});

// Add application services
builder.Services.AddApplicationServices();
builder.Services.AddApplicationBehaviors();

// Add infrastructure services
builder.Services.AddInfrastructureServices(builder.Configuration);

// Add shared infrastructure services
builder.Services.AddRabbitMqMessageBus(builder.Configuration);
builder.Services.AddRepositories();

// Add Prometheus metrics
builder.Services.AddSingleton(Metrics.DefaultRegistry);

// Add health checks
builder.Services.AddBasicHealthChecks();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });

    if (builder.Environment.IsDevelopment())
    {
        options.AddPolicy("Development", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
    }
});

var app = builder.Build();

// Apply database migrations on startup
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    Log.Information("Applying database migrations...");
    await dbContext.Database.MigrateAsync();
    Log.Information("Database migrations applied successfully");
}

// Subscribe to messaging events
Log.Information("Setting up messaging event subscriptions...");
await app.Services.SubscribeToMessagingEventsAsync();

// Configure the HTTP request pipeline

// Add global exception handling
app.UseMiddleware<GlobalExceptionMiddleware>();

// Add request logging
app.UseMiddleware<RequestLoggingMiddleware>();

// Add performance monitoring
app.UseMiddleware<PerformanceMiddleware>();

// Configure Swagger for all environments (useful for staging/production debugging)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Order Service API V1");
    c.RoutePrefix = string.Empty; // Serve Swagger UI at root
    c.DisplayRequestDuration();
    c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
});

// Add CORS
if (app.Environment.IsDevelopment())
{
    app.UseCors("Development");
}
else
{
    app.UseCors("AllowAll");
}

app.UseRouting();

// Add Prometheus HTTP metrics middleware
app.UseHttpMetrics();

// Add health check endpoints
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

// Map controllers
app.MapControllers();

// Map Prometheus metrics endpoint
app.MapMetrics();

// Basic API info endpoint
app.MapGet("/", () => new { 
    Service = "Order Service", 
    Version = "1.0.0", 
    Environment = app.Environment.EnvironmentName,
    Timestamp = DateTime.UtcNow,
    Status = "Running"
})
.WithName("GetServiceInfo")
.WithOpenApi()
.WithTags("Service Info");

Log.Information("Starting Order Service API on {Environment} environment", app.Environment.EnvironmentName);

try
{
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
