using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ECommerceHub.NotificationService.Application.EventHandlers;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Application.Services;
using ECommerceHub.Shared.Domain.Events.Orders;
using ECommerceHub.Shared.Domain.Events.Stock;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Connection;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using ECommerceHub.Shared.Infrastructure.Messaging.Services;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;
using ECommerceHub.Shared.Infrastructure.Messaging.Resilience;
using ECommerceHub.Shared.Infrastructure.Messaging.Monitoring;

namespace ECommerceHub.NotificationService.Application.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNotificationApplication(this IServiceCollection services, IConfiguration configuration)
    {
        // Register event handlers
        services.AddScoped<IMessageHandler<OrderCreatedEvent>, OrderCreatedEventHandler>();
        services.AddScoped<IMessageHandler<StockReservedEvent>, StockReservedEventHandler>();
        services.AddScoped<IMessageHandler<OrderStatusChangedEvent>, OrderStatusChangedEventHandler>();
        
        // Register metrics service
        services.AddSingleton<INotificationMetricsService, NotificationMetricsService>();
        
        // Register monitoring services - simplified for now
        // TODO: Add proper configuration binding for monitoring services
        
        // Register message consumer for notification queue
        services.AddNotificationConsumer();
        
        return services;
    }
    
    /// <summary>
    /// Adds the notification service message consumer with enhanced error handling
    /// </summary>
    private static IServiceCollection AddNotificationConsumer(this IServiceCollection services)
    {
        // Define event type mappings for routing keys
        var eventTypeMapping = new Dictionary<string, Type>
        {
            [ECommerceTopology.OrderCreatedRoutingKey] = typeof(OrderCreatedEvent),
            [ECommerceTopology.StockReservedRoutingKey] = typeof(StockReservedEvent),
            [ECommerceTopology.OrderCancelledRoutingKey] = typeof(OrderStatusChangedEvent),
            [ECommerceTopology.OrderShippedRoutingKey] = typeof(OrderStatusChangedEvent)
        };
        
        // Register basic consumer as hosted service
        services.AddSingleton<IHostedService>(serviceProvider =>
        {
            var logger = serviceProvider.GetRequiredService<ILogger<MessageConsumerService>>();
            var connectionManager = serviceProvider.GetRequiredService<IRabbitMqConnectionManager>();
            
            return new MessageConsumerService(
                serviceProvider,
                logger,
                connectionManager,
                ECommerceTopology.NotificationQueue,
                eventTypeMapping);
        });
        
        return services;
    }
}