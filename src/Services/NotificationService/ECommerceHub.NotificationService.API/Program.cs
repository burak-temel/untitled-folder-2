using ECommerceHub.NotificationService.Infrastructure.Providers;
using ECommerceHub.NotificationService.Infrastructure.TemplateEngine;
using ECommerceHub.NotificationService.Infrastructure.Services;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Application.EventHandlers;
using ECommerceHub.NotificationService.Application.Extensions;
using ECommerceHub.Shared.Infrastructure.Extensions;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using ECommerceHub.Shared.Domain.Events.Orders;
using ECommerceHub.Shared.Domain.Events.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Prometheus;
using Serilog;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() 
    { 
        Title = "ECommerce Notification Service API", 
        Version = "v1",
        Description = "Comprehensive notification service with multi-channel support"
    });
    
    // Include XML comments if available
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

// Database Configuration
// builder.Services.AddDbContext<NotificationDbContext>(options =>
//     options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure provider options
builder.Services.Configure<SendGridOptions>(builder.Configuration.GetSection(SendGridOptions.SectionName));
builder.Services.Configure<TwilioOptions>(builder.Configuration.GetSection(TwilioOptions.SectionName));
builder.Services.Configure<FirebaseOptions>(builder.Configuration.GetSection(FirebaseOptions.SectionName));

// Register SendGrid client
builder.Services.AddSingleton<SendGrid.ISendGridClient>(sp =>
{
    var sendGridOptions = sp.GetRequiredService<IOptions<SendGridOptions>>();
    return new SendGrid.SendGridClient(sendGridOptions.Value.ApiKey ?? "SG.test-key");
});

// Register Twilio client
builder.Services.AddSingleton<Twilio.Rest.Api.V2010.Account.MessageResource>(sp =>
{
    var twilioOptions = sp.GetRequiredService<IOptions<TwilioOptions>>();
    Twilio.TwilioClient.Init(twilioOptions.Value.AccountSid ?? "AC_test", twilioOptions.Value.AuthToken ?? "test_token");
    return null!; // MessageResource is used statically
});

// Register notification services
builder.Services.AddScoped<ITemplateEngine, HandlebarsTemplateEngine>();
builder.Services.AddScoped<IEmailProvider, SendGridEmailProvider>();
builder.Services.AddScoped<ISmsProvider, TwilioSmsProvider>();
builder.Services.AddScoped<IPushProvider, FirebasePushProvider>();

// Register application services
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ITemplateService, TemplateService>();
builder.Services.AddScoped<IUserPreferenceService, UserPreferenceService>();

// Add HTTP client
builder.Services.AddHttpClient();

// Add RabbitMQ messaging services
ECommerceHub.Shared.Infrastructure.Extensions.MessagingServiceCollectionExtensions.AddRabbitMqMessaging(builder.Services, builder.Configuration);

// Add notification application services (includes event handlers and consumer)
builder.Services.AddNotificationApplication(builder.Configuration);

// Add health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty)
    .AddRabbitMQ(rabbitConnectionString: builder.Configuration.GetConnectionString("RabbitMQ") ?? string.Empty);

// Add Prometheus metrics
builder.Services.AddSingleton(Metrics.DefaultRegistry);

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

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Notification Service API V1");
        c.RoutePrefix = string.Empty; // Serve Swagger UI at root
    });
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseSerilogRequestLogging();

// Add Prometheus HTTP metrics middleware
app.UseHttpMetrics();

app.UseRouting();
app.UseAuthorization();

app.MapControllers();

// Map Prometheus metrics endpoint
app.MapMetrics();

app.MapHealthChecks("/health");

// Initialize RabbitMQ topology
await app.Services.InitializeRabbitMqTopologyAsync();

// Consumer will start automatically as a hosted service

// Seed sample data in development
if (app.Environment.IsDevelopment())
{
    // TODO: Add sample template seeding
}

try
{
    Log.Information("Starting ECommerce Notification Service");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "ECommerce Notification Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

// Event subscriptions are now handled by MessageConsumerService
