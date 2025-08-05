using ECommerceHub.StockService.Infrastructure.Messaging.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.API.Examples;

/// <summary>
/// Example class demonstrating how to test concurrent stock reservations
/// This is for demonstration purposes - actual tests should be in the test project
/// </summary>
public class ConcurrentStockReservationTest
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ConcurrentStockReservationTest> _logger;

    public ConcurrentStockReservationTest(IServiceProvider serviceProvider, ILogger<ConcurrentStockReservationTest> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Simulates multiple concurrent order creation events for the same product
    /// to test stock reservation logic under concurrent load
    /// </summary>
    public async Task SimulateConcurrentOrdersAsync()
    {
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        // Create multiple order messages for the same product
        var orderMessages = new List<OrderCreatedMessage>();
        for (int i = 0; i < 10; i++)
        {
            orderMessages.Add(new OrderCreatedMessage
            {
                OrderId = Guid.NewGuid(),
                CustomerId = customerId,
                CustomerEmail = "test@example.com",
                CustomerName = "Test Customer",
                Items = new List<OrderItemMessage>
                {
                    new()
                    {
                        ProductId = productId,
                        ProductName = "Test Product",
                        ProductSku = "TEST-001",
                        Quantity = 2, // Each order requests 2 units
                        UnitPrice = 10.00m,
                        TotalPrice = 20.00m,
                        OrderLineItemId = Guid.NewGuid()
                    }
                },
                TotalAmount = 20.00m,
                Status = "Pending",
                OrderDate = DateTime.UtcNow,
                ReservationTimeoutMinutes = 15,
                CorrelationId = Guid.NewGuid().ToString(),
                PublishedAt = DateTime.UtcNow
            });
        }

        _logger.LogInformation("Starting concurrent stock reservation test with {OrderCount} orders for product {ProductId}",
            orderMessages.Count, productId);

        // Simulate concurrent processing
        var tasks = orderMessages.Select(async order =>
        {
            using var scope = _serviceProvider.CreateScope();
            // In a real scenario, these would be processed through the message bus
            // Here we're just demonstrating the structure
            
            _logger.LogDebug("Processing order {OrderId} for product {ProductId}",
                order.OrderId, productId);

            // Add small random delay to simulate real-world timing
            await Task.Delay(Random.Shared.Next(10, 100));
            
            return order.OrderId;
        });

        var completedOrders = await Task.WhenAll(tasks);
        
        _logger.LogInformation("Completed concurrent processing of {CompletedCount} orders",
            completedOrders.Length);
    }

    /// <summary>
    /// Example of testing stock reservation with insufficient stock scenario
    /// </summary>
    public async Task SimulateInsufficientStockScenarioAsync()
    {
        var productId = Guid.NewGuid();
        
        // Assume we only have 5 units in stock, but orders request 15 total
        var orderMessages = new List<OrderCreatedMessage>
        {
            CreateOrderMessage(productId, 5), // Should succeed
            CreateOrderMessage(productId, 8), // Should fail - insufficient stock
            CreateOrderMessage(productId, 3)  // Should fail - insufficient stock
        };

        _logger.LogInformation("Testing insufficient stock scenario for product {ProductId}", productId);
        
        foreach (var order in orderMessages)
        {
            _logger.LogDebug("Order {OrderId} requesting {Quantity} units",
                order.OrderId, order.Items.First().Quantity);
        }
    }

    private static OrderCreatedMessage CreateOrderMessage(Guid productId, int quantity)
    {
        return new OrderCreatedMessage
        {
            OrderId = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            CustomerEmail = "test@example.com",
            CustomerName = "Test Customer",
            Items = new List<OrderItemMessage>
            {
                new()
                {
                    ProductId = productId,
                    ProductName = "Test Product",
                    ProductSku = "TEST-001",
                    Quantity = quantity,
                    UnitPrice = 10.00m,
                    TotalPrice = quantity * 10.00m,
                    OrderLineItemId = Guid.NewGuid()
                }
            },
            TotalAmount = quantity * 10.00m,
            Status = "Pending",
            OrderDate = DateTime.UtcNow,
            ReservationTimeoutMinutes = 15,
            CorrelationId = Guid.NewGuid().ToString(),
            PublishedAt = DateTime.UtcNow
        };
    }
}

/// <summary>
/// Expected outcomes for concurrent stock reservation tests:
/// 
/// 1. **Atomic Operations**: Each stock reservation should be atomic, 
///    preventing overselling even under high concurrency.
/// 
/// 2. **Distributed Locking**: The distributed lock service should prevent 
///    race conditions when multiple orders request the same product simultaneously.
/// 
/// 3. **Optimistic Concurrency**: Database-level optimistic concurrency control 
///    should handle conflicts when stock levels are updated.
/// 
/// 4. **Graceful Failures**: When stock is insufficient, the system should:
///    - Reject the order gracefully
///    - Publish appropriate failure events
///    - Release any partially reserved stock
/// 
/// 5. **Performance**: The system should handle 1000+ concurrent operations 
///    per second with response times under 100ms.
/// 
/// 6. **Reliability**: No stock should be lost or double-allocated during 
///    concurrent operations.
/// </summary>
public static class StockReservationTestScenarios
{
    public const string CONCURRENT_SAME_PRODUCT = "Multiple orders for same product simultaneously";
    public const string INSUFFICIENT_STOCK = "Orders requesting more stock than available";
    public const string PARTIAL_FULFILLMENT = "Orders that can only be partially fulfilled";
    public const string WAREHOUSE_SELECTION = "Automatic warehouse selection for best fulfillment";
    public const string RESERVATION_TIMEOUT = "Stock reservation expiration and cleanup";
    public const string ERROR_RECOVERY = "Error handling and partial rollback scenarios";
}