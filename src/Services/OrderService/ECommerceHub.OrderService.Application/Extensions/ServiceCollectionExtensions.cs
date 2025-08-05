using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ECommerceHub.OrderService.Application.Behaviors;
using ECommerceHub.OrderService.Application.Services;
using ECommerceHub.OrderService.Application.Handlers.Events;
using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;

namespace ECommerceHub.OrderService.Application.Extensions;

/// <summary>
/// Extension methods for configuring application services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds application layer services to the dependency injection container
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Add MediatR
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(assembly);
        });

        // Add AutoMapper
        services.AddAutoMapper(assembly);

        // Add FluentValidation
        services.AddValidatorsFromAssembly(assembly);

        // Add application services
        services.AddScoped<IOrderService, Services.OrderService>();
        services.AddScoped<IOrderMonitoringService, OrderMonitoringService>();
        services.AddSingleton<IOrderMetricsService, OrderMetricsService>();

        // Add event handlers
        services.AddScoped<StockReservedEventHandler>();
        services.AddScoped<StockAvailabilityConfirmedEventHandler>();
        services.AddScoped<StockAvailabilityFailedEventHandler>();

        return services;
    }

    /// <summary>
    /// Adds application-specific behaviors for MediatR pipeline
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddApplicationBehaviors(this IServiceCollection services)
    {
        // Add pipeline behaviors
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>));

        return services;
    }

    /// <summary>
    /// Subscribes to messaging events required by the Order Service
    /// </summary>
    /// <param name="serviceProvider">The service provider</param>
    /// <returns>Task representing the async operation</returns>
    public static async Task SubscribeToMessagingEventsAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var messageBus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<StockReservedEventHandler>>();
        
        logger.LogInformation("Subscribing to messaging queues...");
        
        // Subscribe to StockReservedMessage from Stock Service
        logger.LogInformation("Subscribing to stock.reserved queue...");
        await messageBus.SubscribeAsync<StockReservedMessage>("stock.reserved", async (message, context) =>
        {
            using var handlerScope = serviceProvider.CreateScope();
            var handler = handlerScope.ServiceProvider.GetRequiredService<StockReservedEventHandler>();
            
            try
            {
                await handler.HandleAsync(message, context);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling StockReservedMessage: {Error}", ex.Message);
                throw;
            }
        });

        // Subscribe to StockAvailabilityConfirmedMessage from Stock Service
        logger.LogInformation("Subscribing to stock.availability.confirmed queue...");
        await messageBus.SubscribeAsync<StockAvailabilityConfirmedMessage>("stock.availability.confirmed", async (message, context) =>
        {
            using var handlerScope = serviceProvider.CreateScope();
            var handler = handlerScope.ServiceProvider.GetRequiredService<StockAvailabilityConfirmedEventHandler>();
            
            try
            {
                await handler.HandleAsync(message, context);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling StockAvailabilityConfirmedMessage: {Error}", ex.Message);
                throw;
            }
        });

        // Subscribe to StockAvailabilityFailedMessage from Stock Service
        logger.LogInformation("Subscribing to stock.availability.failed queue...");
        await messageBus.SubscribeAsync<StockAvailabilityFailedMessage>("stock.availability.failed", async (message, context) =>
        {
            using var handlerScope = serviceProvider.CreateScope();
            var handler = handlerScope.ServiceProvider.GetRequiredService<StockAvailabilityFailedEventHandler>();
            
            try
            {
                await handler.HandleAsync(message, context);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling StockAvailabilityFailedMessage: {Error}", ex.Message);
                throw;
            }
        });
        
        logger.LogInformation("Successfully subscribed to all messaging queues");
    }
}