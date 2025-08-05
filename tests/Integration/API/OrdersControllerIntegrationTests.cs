using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.Shared.Common.Models;
using ECommerceHub.Tests.Shared.Factories;
using Xunit;

namespace ECommerceHub.Tests.Integration.API;

/// <summary>
/// Integration tests for OrdersController
/// Tests complete HTTP request/response cycle with in-memory database
/// </summary>
public class OrdersControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;

    public OrdersControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    #region Create Order Tests

    [Fact]
    public async Task CreateOrder_WithValidData_ShouldReturnCreatedOrder()
    {
        // Arrange
        var createOrderDto = new CreateOrderDto
        {
            CustomerId = Guid.NewGuid(),
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@example.com",
                PhoneNumber = "+1-555-123-4567"
            },
            ShippingAddress = new AddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                State = "CA",
                PostalCode = "12345",
                Country = "USA"
            },
            Items = new List<CreateOrderItemDto>
            {
                new()
                {
                    ProductId = Guid.NewGuid(),
                    ProductName = "Test Product",
                    ProductSku = "TEST-001",
                    UnitPrice = 29.99m,
                    Currency = "USD",
                    Quantity = 2
                }
            },
            Notes = "Test order"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/orders", createOrderDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Id.Should().NotBeEmpty();
        result.Data.OrderNumber.Should().NotBeNullOrEmpty();
        result.Data.Status.Should().Be(OrderStatus.Pending);
        result.Data.PaymentStatus.Should().Be(PaymentStatus.Pending);
        result.Data.CustomerId.Should().Be(createOrderDto.CustomerId);
        result.Data.CustomerInfo.Email.Should().Be(createOrderDto.CustomerInfo.Email);
        result.Data.Items.Should().HaveCount(1);
        result.Data.SubTotal.Should().Be(59.98m); // 29.99 * 2
        result.Data.TotalAmount.Should().Be(59.98m);

        // Verify location header
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Contain($"/api/v1/orders/{result.Data.Id}");
    }

    [Fact]
    public async Task CreateOrder_WithInvalidData_ShouldReturnBadRequest()
    {
        // Arrange
        var invalidOrderDto = new CreateOrderDto
        {
            CustomerId = Guid.Empty, // Invalid
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "",
                LastName = "",
                Email = "invalid-email",
                PhoneNumber = ""
            },
            Items = new List<CreateOrderItemDto>() // Empty items
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/orders", invalidOrderDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateOrder_WithNullBody_ShouldReturnBadRequest()
    {
        // Arrange & Act
        var response = await _client.PostAsync("/api/v1/orders", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Get Order Tests

    [Fact]
    public async Task GetOrder_WithExistingId_ShouldReturnOrder()
    {
        // Arrange - First create an order
        var createdOrder = await CreateTestOrderAsync();

        // Act
        var response = await _client.GetAsync($"/api/v1/orders/{createdOrder.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Id.Should().Be(createdOrder.Id);
        result.Data.OrderNumber.Should().Be(createdOrder.OrderNumber);
    }

    [Fact]
    public async Task GetOrder_WithNonExistentId_ShouldReturnNotFound()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/v1/orders/{nonExistentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeFalse();
        result.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task GetOrder_WithInvalidId_ShouldReturnBadRequest()
    {
        // Arrange & Act
        var response = await _client.GetAsync("/api/v1/orders/invalid-guid");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Get Orders Tests

    [Fact]
    public async Task GetOrders_WithDefaultParameters_ShouldReturnPagedResults()
    {
        // Arrange - Create multiple test orders
        await CreateTestOrderAsync();
        await CreateTestOrderAsync();
        await CreateTestOrderAsync();

        // Act
        var response = await _client.GetAsync("/api/v1/orders");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<PagedResult<OrderSummaryDto>>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Items.Should().HaveCountGreaterOrEqualTo(3);
        result.Data.PageInfo.CurrentPage.Should().Be(1);
        result.Data.PageInfo.PageSize.Should().Be(20);
        result.Data.PageInfo.TotalItems.Should().BeGreaterOrEqualTo(3);
    }

    [Fact]
    public async Task GetOrders_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange - Create test orders
        for (int i = 0; i < 5; i++)
        {
            await CreateTestOrderAsync();
        }

        // Act
        var response = await _client.GetAsync("/api/v1/orders?page=1&pageSize=2");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<PagedResult<OrderSummaryDto>>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data!.Items.Should().HaveCount(2);
        result.Data.PageInfo.CurrentPage.Should().Be(1);
        result.Data.PageInfo.PageSize.Should().Be(2);
    }

    [Fact]
    public async Task GetOrders_WithStatusFilter_ShouldReturnFilteredResults()
    {
        // Arrange - Create and confirm an order
        var createdOrder = await CreateTestOrderAsync();
        await UpdateOrderStatusAsync(createdOrder.Id, OrderStatus.Confirmed);

        // Act
        var response = await _client.GetAsync($"/api/v1/orders?status={OrderStatus.Confirmed}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<PagedResult<OrderSummaryDto>>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data!.Items.Should().NotBeEmpty();
        result.Data.Items.Should().OnlyContain(order => order.Status == OrderStatus.Confirmed);
    }

    #endregion

    #region Update Order Status Tests

    [Fact]
    public async Task UpdateOrderStatus_WithValidStatus_ShouldUpdateOrder()
    {
        // Arrange
        var createdOrder = await CreateTestOrderAsync();
        var updateStatusDto = new UpdateOrderStatusDto
        {
            Status = OrderStatus.Confirmed,
            Notes = "Order confirmed by customer service"
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/status", updateStatusDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data!.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public async Task UpdateOrderStatus_WithInvalidTransition_ShouldReturnBadRequest()
    {
        // Arrange - Create and deliver an order (end state)
        var createdOrder = await CreateTestOrderAsync();
        await UpdateOrderStatusAsync(createdOrder.Id, OrderStatus.Confirmed);
        await UpdateOrderStatusAsync(createdOrder.Id, OrderStatus.Shipped);
        await UpdateOrderStatusAsync(createdOrder.Id, OrderStatus.Delivered);

        var updateStatusDto = new UpdateOrderStatusDto
        {
            Status = OrderStatus.Pending, // Invalid transition from Delivered
            Notes = "Invalid transition"
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/status", updateStatusDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Cancel Order Tests

    [Fact]
    public async Task CancelOrder_WithValidOrder_ShouldCancelOrder()
    {
        // Arrange
        var createdOrder = await CreateTestOrderAsync();
        var cancelOrderDto = new CancelOrderDto
        {
            Reason = "Customer requested cancellation",
            Notes = "Customer changed mind"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/cancel", cancelOrderDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data!.Status.Should().Be(OrderStatus.Cancelled);
        result.Data.CancellationReason.Should().Be(cancelOrderDto.Reason);
    }

    [Fact]
    public async Task CancelOrder_WithDeliveredOrder_ShouldReturnBadRequest()
    {
        // Arrange - Create and deliver an order
        var createdOrder = await CreateTestOrderAsync();
        await UpdateOrderStatusAsync(createdOrder.Id, OrderStatus.Confirmed);
        await UpdateOrderStatusAsync(createdOrder.Id, OrderStatus.Shipped);
        await UpdateOrderStatusAsync(createdOrder.Id, OrderStatus.Delivered);

        var cancelOrderDto = new CancelOrderDto
        {
            Reason = "Cannot cancel delivered order"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/cancel", cancelOrderDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Customer Orders Tests

    [Fact]
    public async Task GetCustomerOrders_WithExistingCustomer_ShouldReturnCustomerOrders()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        await CreateTestOrderAsync(customerId);
        await CreateTestOrderAsync(customerId);
        await CreateTestOrderAsync(); // Different customer

        // Act
        var response = await _client.GetAsync($"/api/v1/orders/customer/{customerId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<PagedResult<OrderSummaryDto>>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data!.Items.Should().HaveCount(2);
        result.Data.Items.Should().OnlyContain(order => order.CustomerId == customerId);
    }

    #endregion

    #region Order Statistics Tests

    [Fact]
    public async Task GetOrderStatistics_ShouldReturnStatistics()
    {
        // Arrange - Create test orders with different statuses
        await CreateTestOrderAsync();
        var confirmedOrder = await CreateTestOrderAsync();
        await UpdateOrderStatusAsync(confirmedOrder.Id, OrderStatus.Confirmed);

        // Act
        var response = await _client.GetAsync("/api/v1/orders/statistics");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderStatisticsDto>>(content, _jsonOptions);
        
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.TotalOrders.Should().BeGreaterOrEqualTo(2);
        result.Data.OrdersByStatus.Should().ContainKey(OrderStatus.Pending);
        result.Data.OrdersByStatus.Should().ContainKey(OrderStatus.Confirmed);
    }

    #endregion

    #region Helper Methods

    private async Task<OrderDto> CreateTestOrderAsync(Guid? customerId = null)
    {
        var createOrderDto = new CreateOrderDto
        {
            CustomerId = customerId ?? Guid.NewGuid(),
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "Test",
                LastName = "Customer",
                Email = "test@example.com",
                PhoneNumber = "+1-555-000-0000"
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
                    ProductId = Guid.NewGuid(),
                    ProductName = "Test Product",
                    ProductSku = "TEST-001",
                    UnitPrice = 10.00m,
                    Currency = "USD",
                    Quantity = 1
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/api/v1/orders", createOrderDto);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);

        return result!.Data!;
    }

    private async Task UpdateOrderStatusAsync(Guid orderId, OrderStatus status)
    {
        var updateStatusDto = new UpdateOrderStatusDto
        {
            Status = status,
            Notes = $"Updated to {status} for testing"
        };

        var response = await _client.PutAsJsonAsync($"/api/v1/orders/{orderId}/status", updateStatusDto);
        response.EnsureSuccessStatusCode();
    }

    #endregion
}