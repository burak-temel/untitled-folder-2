using ECommerceHub.OrderService.Domain.Events;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Topology;
using ECommerceHub.StockService.Infrastructure.Messaging.Handlers;
using ECommerceHub.StockService.Infrastructure.Messaging.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.Messaging.Services;

/// <summary>
/// Background service that manages message queue subscriptions for the Stock Service
/// </summary>
public class StockMessageSubscriptionService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<StockMessageSubscriptionService> _logger;
    private readonly List<CancellationTokenSource> _subscriptionCancellationTokens;

    public StockMessageSubscriptionService(
        IServiceProvider serviceProvider,
        ILogger<StockMessageSubscriptionService> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _subscriptionCancellationTokens = new List<CancellationTokenSource>();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting Stock Service message subscriptions...");

        try
        {
            // Wait a moment for services to be fully initialized
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

            // Subscribe to OrderCreated events
            await SubscribeToOrderCreatedEventsAsync(stoppingToken);
            
            // Subscribe to OrderConfirmed events
            await SubscribeToOrderConfirmedEventsAsync(stoppingToken);

            _logger.LogInformation("Stock Service message subscriptions started successfully");

            // Keep the service running
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Stock Service message subscription service is stopping");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Stock Service message subscription service");
            throw;
        }
    }

    private async Task SubscribeToOrderCreatedEventsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var messageBus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            
            _logger.LogInformation("Subscribing to OrderCreated events on queue: {QueueName}", ECommerceTopology.StockOrderCreatedQueue);

            // Create a cancellation token for this subscription
            var subscriptionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _subscriptionCancellationTokens.Add(subscriptionCts);

            await messageBus.SubscribeAsync<OrderCreatedMessage>(
                ECommerceTopology.StockOrderCreatedQueue,
                async (message, context) =>
                {
                    using var handlerScope = _serviceProvider.CreateScope();
                    var handler = handlerScope.ServiceProvider.GetRequiredService<OrderCreatedEventHandler>();
                    
                    _logger.LogDebug("Received OrderCreated message for Order {OrderId}", message.OrderId);
                    
                    await handler.HandleAsync(message, context);
                },
                subscriptionCts.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subscribing to OrderCreated events");
            throw;
        }
    }

    private async Task SubscribeToOrderConfirmedEventsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var messageBus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            
            _logger.LogInformation("Subscribing to OrderConfirmed events on queue: {QueueName}", ECommerceTopology.StockOrderConfirmedQueue);

            // Create a cancellation token for this subscription
            var subscriptionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _subscriptionCancellationTokens.Add(subscriptionCts);

            await messageBus.SubscribeAsync<OrderConfirmedEvent>(
                ECommerceTopology.StockOrderConfirmedQueue,
                async (message, context) =>
                {
                    using var handlerScope = _serviceProvider.CreateScope();
                    var handler = handlerScope.ServiceProvider.GetRequiredService<OrderConfirmedEventHandler>();
                    
                    _logger.LogDebug("Received OrderConfirmed message for Order {OrderId}", message.OrderId);
                    
                    await handler.HandleAsync(message, context);
                },
                subscriptionCts.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subscribing to OrderConfirmed events");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping Stock Service message subscriptions...");

        // Cancel all subscription tokens
        foreach (var cts in _subscriptionCancellationTokens)
        {
            try
            {
                cts.Cancel();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error cancelling subscription token");
            }
        }

        await base.StopAsync(cancellationToken);
        
        _logger.LogInformation("Stock Service message subscriptions stopped");
    }

    public override void Dispose()
    {
        // Dispose all cancellation token sources
        foreach (var cts in _subscriptionCancellationTokens)
        {
            try
            {
                cts?.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing subscription cancellation token");
            }
        }

        _subscriptionCancellationTokens.Clear();
        base.Dispose();
    }
}

/// <summary>
/// Extension methods for registering Stock Service messaging
/// </summary>
public static class StockMessagingServiceExtensions
{
    /// <summary>
    /// Adds Stock Service message handlers and subscriptions
    /// </summary>
    public static IServiceCollection AddStockMessaging(this IServiceCollection services)
    {
        // Register message handlers
        services.AddScoped<OrderCreatedEventHandler>();
        services.AddScoped<OrderConfirmedEventHandler>();

        // Register subscription service
        services.AddHostedService<StockMessageSubscriptionService>();

        return services;
    }
}