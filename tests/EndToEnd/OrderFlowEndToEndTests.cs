using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.Shared.Common.Models;
using ECommerceHub.Tests.Shared.Utilities;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Xunit;

namespace ECommerceHub.Tests.EndToEnd;

/// <summary>
/// End-to-end tests for complete order processing flow
/// Tests integration between Order, Stock, Payment, and Notification services
/// </summary>
public class OrderFlowEndToEndTests : IAsyncLifetime
{
    private PostgreSqlContainer? _postgresContainer;
    private RabbitMqContainer? _rabbitMqContainer;
    private WebApplicationFactory<Program>? _orderServiceFactory;
    private WebApplicationFactory<StockService.API.Program>? _stockServiceFactory;
    private WebApplicationFactory<NotificationService.API.Program>? _notificationServiceFactory;
    private HttpClient? _orderClient;
    private HttpClient? _stockClient;
    private HttpClient? _notificationClient;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InitializeAsync()
    {
        // Start test containers
        _postgresContainer = await TestContainerHelper.CreatePostgreSqlContainerAsync();
        _rabbitMqContainer = await TestContainerHelper.CreateRabbitMqContainerAsync();

        // Setup connection strings
        var connectionString = TestContainerHelper.GetPostgreSqlConnectionString(_postgresContainer);
        var rabbitMqConnectionString = TestContainerHelper.GetRabbitMqConnectionString(_rabbitMqContainer);

        // Create web application factories with test containers
        _orderServiceFactory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Override database and message bus connections
                    services.Configure<DatabaseOptions>(options => options.ConnectionString = connectionString);
                    services.Configure<MessageBusOptions>(options => options.ConnectionString = rabbitMqConnectionString);
                });
            });

        _stockServiceFactory = new WebApplicationFactory<StockService.API.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.Configure<DatabaseOptions>(options => options.ConnectionString = connectionString);
                    services.Configure<MessageBusOptions>(options => options.ConnectionString = rabbitMqConnectionString);
                });
            });

        _notificationServiceFactory = new WebApplicationFactory<NotificationService.API.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.Configure<MessageBusOptions>(options => options.ConnectionString = rabbitMqConnectionString);
                });
            });

        // Create HTTP clients
        _orderClient = _orderServiceFactory.CreateClient();
        _stockClient = _stockServiceFactory.CreateClient();
        _notificationClient = _notificationServiceFactory.CreateClient();

        // Wait for services to be ready
        await WaitForServicesAsync();
    }

    public async Task DisposeAsync()
    {
        _orderClient?.Dispose();
        _stockClient?.Dispose();
        _notificationClient?.Dispose();
        _orderServiceFactory?.Dispose();
        _stockServiceFactory?.Dispose();
        _notificationServiceFactory?.Dispose();

        if (_postgresContainer != null)
            await _postgresContainer.DisposeAsync();

        if (_rabbitMqContainer != null)
            await _rabbitMqContainer.DisposeAsync();
    }

    #region Complete Order Flow Tests

    [Fact]
    public async Task CompleteOrderFlow_WithSufficientStock_ShouldProcessOrderSuccessfully()
    {
        // Arrange - Setup test data
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var orderQuantity = 2;
        var stockQuantity = 10;

        // Step 1: Create product in stock service
        var createProductDto = new CreateProductDto
        {
            Id = productId,
            Name = "Test Product E2E",
            Description = "End-to-end test product",
            Sku = "E2E-001",
            Category = "Test Category"
        };

        var productResponse = await _stockClient!.PostAsJsonAsync("/api/v1/products", createProductDto);
        productResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        // Step 2: Create warehouse and add stock
        var createWarehouseDto = new CreateWarehouseDto
        {
            Id = warehouseId,
            Name = "Test Warehouse",
            Code = "TWH",
            Address = "123 Warehouse St, Test City, TC 12345"
        };

        var warehouseResponse = await _stockClient.PostAsJsonAsync("/api/v1/warehouses", createWarehouseDto);
        warehouseResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var addStockDto = new AddStockDto
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            Quantity = stockQuantity,
            Notes = "Initial stock for E2E test"
        };

        var stockResponse = await _stockClient.PostAsJsonAsync("/api/v1/stock/add", addStockDto);
        stockResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 3: Create order
        var createOrderDto = new CreateOrderDto
        {
            CustomerId = customerId,
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@e2etest.com",
                PhoneNumber = "+1-555-999-0001"
            },
            ShippingAddress = new AddressDto
            {
                Street = "456 Customer Ave",
                City = "Customer City",
                State = "CS",
                PostalCode = "54321",
                Country = "USA"
            },
            Items = new List<CreateOrderItemDto>
            {
                new()
                {
                    ProductId = productId,
                    ProductName = "Test Product E2E",
                    ProductSku = "E2E-001",
                    UnitPrice = 25.99m,
                    Currency = "USD",
                    Quantity = orderQuantity
                }
            },
            Notes = "End-to-end test order"
        };

        var orderResponse = await _orderClient!.PostAsJsonAsync("/api/v1/orders", createOrderDto);

        // Assert order creation
        orderResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderContent = await orderResponse.Content.ReadAsStringAsync();
        var orderResult = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(orderContent, _jsonOptions);
        
        orderResult.Should().NotBeNull();
        orderResult!.Success.Should().BeTrue();
        var createdOrder = orderResult.Data!;

        // Step 4: Verify stock reservation
        await Task.Delay(2000); // Wait for async processing

        var stockCheckResponse = await _stockClient.GetAsync($"/api/v1/stock/product/{productId}/warehouse/{warehouseId}");
        stockCheckResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var stockContent = await stockCheckResponse.Content.ReadAsStringAsync();
        var stockResult = JsonSerializer.Deserialize<ApiResponse<StockItemDto>>(stockContent, _jsonOptions);
        
        stockResult!.Data!.QuantityAvailable.Should().Be(stockQuantity - orderQuantity);
        stockResult.Data.QuantityReserved.Should().Be(orderQuantity);

        // Step 5: Confirm order (triggers payment processing)
        var confirmOrderDto = new UpdateOrderStatusDto
        {
            Status = OrderStatus.Confirmed,
            Notes = "Order confirmed for E2E test"
        };

        var confirmResponse = await _orderClient.PutAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/status", confirmOrderDto);
        confirmResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 6: Simulate payment completion
        var paymentDto = new UpdatePaymentDto
        {
            PaymentStatus = PaymentStatus.Paid,
            PaymentMethod = "Credit Card",
            TransactionId = $"TXN-E2E-{Guid.NewGuid():N}",
            Notes = "E2E test payment"
        };

        var paymentResponse = await _orderClient.PutAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/payment", paymentDto);
        paymentResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 7: Ship order
        var shipOrderDto = new UpdateOrderStatusDto
        {
            Status = OrderStatus.Shipped,
            TrackingNumber = $"TRK-E2E-{DateTime.UtcNow:yyyyMMdd}-001",
            Notes = "Order shipped for E2E test"
        };

        var shipResponse = await _orderClient.PutAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/status", shipOrderDto);
        shipResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 8: Verify final stock levels (reservation should be confirmed as sold)
        await Task.Delay(2000); // Wait for async processing

        var finalStockResponse = await _stockClient.GetAsync($"/api/v1/stock/product/{productId}/warehouse/{warehouseId}");
        var finalStockContent = await finalStockResponse.Content.ReadAsStringAsync();
        var finalStockResult = JsonSerializer.Deserialize<ApiResponse<StockItemDto>>(finalStockContent, _jsonOptions);
        
        finalStockResult!.Data!.QuantityAvailable.Should().Be(stockQuantity - orderQuantity);
        finalStockResult.Data.QuantityReserved.Should().Be(0); // Reservation confirmed as sale

        // Step 9: Verify notifications were sent
        await Task.Delay(3000); // Wait for notification processing

        var notificationsResponse = await _notificationClient!.GetAsync($"/api/v1/notifications/customer/{customerId}");
        notificationsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var notificationsContent = await notificationsResponse.Content.ReadAsStringAsync();
        var notificationsResult = JsonSerializer.Deserialize<ApiResponse<PagedResult<NotificationDto>>>(notificationsContent, _jsonOptions);
        
        notificationsResult!.Data!.Items.Should().NotBeEmpty();
        var notifications = notificationsResult.Data.Items.ToList();

        // Should have notifications for: order created, payment confirmed, order shipped
        notifications.Should().HaveCountGreaterOrEqualTo(3);
        notifications.Should().Contain(n => n.Type == "OrderCreated");
        notifications.Should().Contain(n => n.Type == "PaymentConfirmed");
        notifications.Should().Contain(n => n.Type == "OrderShipped");

        // Step 10: Verify final order state
        var finalOrderResponse = await _orderClient.GetAsync($"/api/v1/orders/{createdOrder.Id}");
        var finalOrderContent = await finalOrderResponse.Content.ReadAsStringAsync();
        var finalOrderResult = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(finalOrderContent, _jsonOptions);
        
        finalOrderResult!.Data!.Status.Should().Be(OrderStatus.Shipped);
        finalOrderResult.Data.PaymentStatus.Should().Be(PaymentStatus.Paid);
        finalOrderResult.Data.TrackingNumber.Should().NotBeNullOrEmpty();
        finalOrderResult.Data.ShippedDate.Should().NotBeNull();
    }

    [Fact]
    public async Task OrderFlow_WithInsufficientStock_ShouldFailWithConflict()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var orderQuantity = 10;
        var stockQuantity = 5; // Insufficient

        // Setup product and stock
        await SetupProductAndStock(productId, warehouseId, stockQuantity);

        var createOrderDto = new CreateOrderDto
        {
            CustomerId = Guid.NewGuid(),
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "Jane",
                LastName = "Smith",
                Email = "jane.smith@e2etest.com",
                PhoneNumber = "+1-555-999-0002"
            },
            ShippingAddress = new AddressDto
            {
                Street = "789 Test Blvd",
                City = "Test Town",
                State = "TT",
                PostalCode = "98765",
                Country = "USA"
            },
            Items = new List<CreateOrderItemDto>
            {
                new()
                {
                    ProductId = productId,
                    ProductName = "Test Product",
                    UnitPrice = 15.99m,
                    Currency = "USD",
                    Quantity = orderQuantity
                }
            }
        };

        // Act
        var response = await _orderClient!.PostAsJsonAsync("/api/v1/orders", createOrderDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);
        
        result!.Success.Should().BeFalse();
        result.Errors.Should().Contain(error => error.Contains("insufficient stock"));
    }

    [Fact]
    public async Task OrderCancellationFlow_ShouldReleaseReservedStock()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var orderQuantity = 3;
        var stockQuantity = 10;

        await SetupProductAndStock(productId, warehouseId, stockQuantity);

        // Create order
        var order = await CreateTestOrder(productId, orderQuantity);

        // Verify stock is reserved
        await Task.Delay(2000);
        var stockAfterOrder = await GetStockItem(productId, warehouseId);
        stockAfterOrder!.QuantityReserved.Should().Be(orderQuantity);

        // Act - Cancel order
        var cancelOrderDto = new CancelOrderDto
        {
            Reason = "Customer requested cancellation",
            Notes = "E2E test cancellation"
        };

        var cancelResponse = await _orderClient!.PostAsJsonAsync($"/api/v1/orders/{order.Id}/cancel", cancelOrderDto);

        // Assert
        cancelResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify stock reservation is released
        await Task.Delay(2000);
        var stockAfterCancellation = await GetStockItem(productId, warehouseId);
        stockAfterCancellation!.QuantityReserved.Should().Be(0);
        stockAfterCancellation.QuantityAvailable.Should().Be(stockQuantity);

        // Verify order status
        var orderResponse = await _orderClient.GetAsync($"/api/v1/orders/{order.Id}");
        var orderContent = await orderResponse.Content.ReadAsStringAsync();
        var orderResult = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(orderContent, _jsonOptions);
        
        orderResult!.Data!.Status.Should().Be(OrderStatus.Cancelled);
        orderResult.Data.CancellationReason.Should().Be(cancelOrderDto.Reason);
    }

    #endregion

    #region Helper Methods

    private async Task WaitForServicesAsync()
    {
        var maxAttempts = 30;
        var delayBetweenAttempts = TimeSpan.FromSeconds(1);

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            try
            {
                var healthTasks = new[]
                {
                    _orderClient!.GetAsync("/health"),
                    _stockClient!.GetAsync("/health"),
                    _notificationClient!.GetAsync("/health")
                };

                var healthResponses = await Task.WhenAll(healthTasks);

                if (healthResponses.All(r => r.StatusCode == HttpStatusCode.OK))
                {
                    return; // All services are ready
                }
            }
            catch
            {
                // Ignore exceptions during health checks
            }

            await Task.Delay(delayBetweenAttempts);
        }

        throw new TimeoutException("Services did not become ready within the expected time");
    }

    private async Task SetupProductAndStock(Guid productId, Guid warehouseId, int stockQuantity)
    {
        // Create product
        var createProductDto = new CreateProductDto
        {
            Id = productId,
            Name = "Test Product",
            Description = "Test product for E2E",
            Sku = $"E2E-{productId:N}",
            Category = "Test"
        };

        await _stockClient!.PostAsJsonAsync("/api/v1/products", createProductDto);

        // Create warehouse
        var createWarehouseDto = new CreateWarehouseDto
        {
            Id = warehouseId,
            Name = "Test Warehouse",
            Code = $"TW{warehouseId:N}"[..8],
            Address = "Test Address"
        };

        await _stockClient.PostAsJsonAsync("/api/v1/warehouses", createWarehouseDto);

        // Add stock
        var addStockDto = new AddStockDto
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            Quantity = stockQuantity,
            Notes = "Initial stock for E2E test"
        };

        await _stockClient.PostAsJsonAsync("/api/v1/stock/add", addStockDto);
    }

    private async Task<OrderDto> CreateTestOrder(Guid productId, int quantity)
    {
        var createOrderDto = new CreateOrderDto
        {
            CustomerId = Guid.NewGuid(),
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "Test",
                LastName = "Customer",
                Email = "test@e2etest.com",
                PhoneNumber = "+1-555-999-9999"
            },
            ShippingAddress = new AddressDto
            {
                Street = "123 Test St",
                City = "Test City",
                State = "TS",
                PostalCode = "12345",
                Country = "USA"
            },
            Items = new List<CreateOrderItemDto>
            {
                new()
                {
                    ProductId = productId,
                    ProductName = "Test Product",
                    UnitPrice = 10.00m,
                    Currency = "USD",
                    Quantity = quantity
                }
            }
        };

        var response = await _orderClient!.PostAsJsonAsync("/api/v1/orders", createOrderDto);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);

        return result!.Data!;
    }

    private async Task<StockItemDto?> GetStockItem(Guid productId, Guid warehouseId)
    {
        var response = await _stockClient!.GetAsync($"/api/v1/stock/product/{productId}/warehouse/{warehouseId}");
        
        if (response.StatusCode != HttpStatusCode.OK)
            return null;

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<StockItemDto>>(content, _jsonOptions);

        return result?.Data;
    }

    #endregion
}