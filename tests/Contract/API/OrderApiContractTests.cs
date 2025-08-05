using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Json.Schema;
using Microsoft.AspNetCore.Mvc.Testing;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.Shared.Common.Models;
using Xunit;

namespace ECommerceHub.Tests.Contract.API;

/// <summary>
/// Contract tests for Order API to ensure API responses match expected schemas
/// These tests validate the structure and format of API contracts
/// </summary>
public class OrderApiContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;

    public OrderApiContractTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    [Fact]
    public async Task CreateOrder_Request_ShouldMatchSchema()
    {
        // Arrange
        var createOrderRequest = new CreateOrderDto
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
            Notes = "Test order for contract validation"
        };

        var requestJson = JsonSerializer.Serialize(createOrderRequest, _jsonOptions);
        var schema = await LoadJsonSchema("CreateOrderRequest.json");

        // Act & Assert
        var jsonDocument = JsonDocument.Parse(requestJson);
        var evaluation = schema.Evaluate(jsonDocument.RootElement);
        
        evaluation.IsValid.Should().BeTrue($"Request should match schema. Errors: {string.Join(", ", evaluation.Errors?.Select(e => e.Value) ?? Array.Empty<string>())}");
    }

    [Fact]
    public async Task CreateOrder_Response_ShouldMatchSchema()
    {
        // Arrange
        var createOrderRequest = new CreateOrderDto
        {
            CustomerId = Guid.NewGuid(),
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "Jane",
                LastName = "Smith",
                Email = "jane.smith@example.com",
                PhoneNumber = "+1-555-987-6543"
            },
            ShippingAddress = new AddressDto
            {
                Street = "456 Oak Avenue",
                City = "Test City",
                State = "TX",
                PostalCode = "54321",
                Country = "USA"
            },
            Items = new List<CreateOrderItemDto>
            {
                new()
                {
                    ProductId = Guid.NewGuid(),
                    ProductName = "Contract Test Product",
                    ProductSku = "CONTRACT-001",
                    UnitPrice = 15.99m,
                    Currency = "USD",
                    Quantity = 1
                }
            }
        };

        var schema = await LoadJsonSchema("OrderResponse.json");

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/orders", createOrderRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var jsonDocument = JsonDocument.Parse(responseContent);
        var evaluation = schema.Evaluate(jsonDocument.RootElement);
        
        evaluation.IsValid.Should().BeTrue($"Response should match schema. Errors: {string.Join(", ", evaluation.Errors?.Select(e => e.Value) ?? Array.Empty<string>())}");

        // Additional contract validations
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(responseContent, _jsonOptions);
        
        // Validate specific contract requirements
        apiResponse!.Success.Should().BeTrue();
        apiResponse.StatusCode.Should().Be(201);
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.OrderNumber.Should().MatchRegex(@"^ORD-\d{8}-[A-Z0-9]{6}$");
        apiResponse.Data.Id.Should().NotBeEmpty();
        apiResponse.Data.CustomerId.Should().Be(createOrderRequest.CustomerId);
        apiResponse.Data.CustomerInfo.Email.Should().Be(createOrderRequest.CustomerInfo.Email);
        apiResponse.Data.Items.Should().HaveCount(1);
        apiResponse.Data.SubTotal.Should().Be(15.99m);
        apiResponse.Data.TotalAmount.Should().Be(15.99m);
    }

    [Fact]
    public async Task GetOrder_Response_ShouldMatchSchema()
    {
        // Arrange - First create an order
        var createdOrder = await CreateTestOrder();
        var schema = await LoadJsonSchema("OrderResponse.json");

        // Act
        var response = await _client.GetAsync($"/api/v1/orders/{createdOrder.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var jsonDocument = JsonDocument.Parse(responseContent);
        var evaluation = schema.Evaluate(jsonDocument.RootElement);
        
        evaluation.IsValid.Should().BeTrue($"Response should match schema. Errors: {string.Join(", ", evaluation.Errors?.Select(e => e.Value) ?? Array.Empty<string>())}");
    }

    [Fact]
    public async Task GetOrders_Response_ShouldMatchPaginatedSchema()
    {
        // Arrange - Create multiple orders
        await CreateTestOrder();
        await CreateTestOrder();

        // Act
        var response = await _client.GetAsync("/api/v1/orders?page=1&pageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<PagedResult<OrderSummaryDto>>>(responseContent, _jsonOptions);
        
        // Validate paginated response structure
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Items.Should().NotBeEmpty();
        apiResponse.Data.PageInfo.Should().NotBeNull();
        apiResponse.Data.PageInfo.CurrentPage.Should().Be(1);
        apiResponse.Data.PageInfo.PageSize.Should().Be(10);
        apiResponse.Data.PageInfo.TotalItems.Should().BeGreaterOrEqualTo(2);
        
        // Validate each order summary item structure
        foreach (var orderSummary in apiResponse.Data.Items)
        {
            orderSummary.Id.Should().NotBeEmpty();
            orderSummary.OrderNumber.Should().MatchRegex(@"^ORD-\d{8}-[A-Z0-9]{6}$");
            orderSummary.CustomerId.Should().NotBeEmpty();
            orderSummary.Status.Should().BeDefined();
            orderSummary.PaymentStatus.Should().BeDefined();
            orderSummary.OrderDate.Should().BeBefore(DateTime.UtcNow);
            orderSummary.TotalAmount.Should().BeGreaterThan(0);
        }
    }

    [Fact]
    public async Task ErrorResponse_ShouldMatchErrorSchema()
    {
        // Arrange - Make request with invalid data
        var invalidRequest = new CreateOrderDto
        {
            CustomerId = Guid.Empty, // Invalid
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "",
                LastName = "",
                Email = "invalid-email"
            },
            Items = new List<CreateOrderItemDto>() // Empty
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/orders", invalidRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(responseContent, _jsonOptions);
        
        // Validate error response structure
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeFalse();
        apiResponse.StatusCode.Should().Be(400);
        apiResponse.Data.Should().BeNull();
        apiResponse.Errors.Should().NotBeEmpty();
        apiResponse.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task UpdateOrderStatus_Response_ShouldMatchSchema()
    {
        // Arrange
        var createdOrder = await CreateTestOrder();
        var updateStatusRequest = new UpdateOrderStatusDto
        {
            Status = OrderService.Domain.Enums.OrderStatus.Confirmed,
            Notes = "Order confirmed for contract test"
        };
        var schema = await LoadJsonSchema("OrderResponse.json");

        // Act
        var response = await _client.PutAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/status", updateStatusRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var jsonDocument = JsonDocument.Parse(responseContent);
        var evaluation = schema.Evaluate(jsonDocument.RootElement);
        
        evaluation.IsValid.Should().BeTrue($"Response should match schema. Errors: {string.Join(", ", evaluation.Errors?.Select(e => e.Value) ?? Array.Empty<string>())}");

        // Validate status update
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(responseContent, _jsonOptions);
        apiResponse!.Data!.Status.Should().Be(OrderService.Domain.Enums.OrderStatus.Confirmed);
    }

    [Fact]
    public async Task CancelOrder_Response_ShouldMatchSchema()
    {
        // Arrange
        var createdOrder = await CreateTestOrder();
        var cancelRequest = new CancelOrderDto
        {
            Reason = "Customer requested cancellation",
            Notes = "Contract test cancellation"
        };
        var schema = await LoadJsonSchema("OrderResponse.json");

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/orders/{createdOrder.Id}/cancel", cancelRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var jsonDocument = JsonDocument.Parse(responseContent);
        var evaluation = schema.Evaluate(jsonDocument.RootElement);
        
        evaluation.IsValid.Should().BeTrue($"Response should match schema. Errors: {string.Join(", ", evaluation.Errors?.Select(e => e.Value) ?? Array.Empty<string>())}");

        // Validate cancellation
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(responseContent, _jsonOptions);
        apiResponse!.Data!.Status.Should().Be(OrderService.Domain.Enums.OrderStatus.Cancelled);
        apiResponse.Data.CancellationReason.Should().Be(cancelRequest.Reason);
    }

    [Fact]
    public async Task ApiResponse_TimestampFormat_ShouldBeIso8601()
    {
        // Arrange
        var createdOrder = await CreateTestOrder();

        // Act
        var response = await _client.GetAsync($"/api/v1/orders/{createdOrder.Id}");

        // Assert
        var responseContent = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(responseContent, _jsonOptions);
        
        // Validate timestamp format (ISO 8601)
        apiResponse!.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        
        // Check that timestamp can be parsed from string
        var timestampString = JsonDocument.Parse(responseContent)
            .RootElement
            .GetProperty("timestamp")
            .GetString();
        
        DateTime.TryParse(timestampString, out var parsedTimestamp).Should().BeTrue();
        parsedTimestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task ResponseHeaders_ShouldIncludeRequiredHeaders()
    {
        // Arrange
        var createOrderRequest = new CreateOrderDto
        {
            CustomerId = Guid.NewGuid(),
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "Header",
                LastName = "Test",
                Email = "header.test@example.com"
            },
            ShippingAddress = new AddressDto
            {
                Street = "123 Header St",
                City = "Header City",
                State = "HC",
                PostalCode = "12345",
                Country = "USA"
            },
            Items = new List<CreateOrderItemDto>
            {
                new()
                {
                    ProductId = Guid.NewGuid(),
                    ProductName = "Header Test Product",
                    UnitPrice = 10.00m,
                    Currency = "USD",
                    Quantity = 1
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/orders", createOrderRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        // Validate required headers
        response.Headers.Should().ContainKey("Location");
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        
        // Validate Location header format
        var location = response.Headers.Location?.ToString();
        location.Should().NotBeNullOrEmpty();
        location.Should().Match("/api/v1/orders/*");
    }

    private async Task<OrderDto> CreateTestOrder()
    {
        var createOrderRequest = new CreateOrderDto
        {
            CustomerId = Guid.NewGuid(),
            CustomerInfo = new CustomerInfoDto
            {
                FirstName = "Contract",
                LastName = "Test",
                Email = "contract.test@example.com"
            },
            ShippingAddress = new AddressDto
            {
                Street = "123 Contract St",
                City = "Contract City",
                State = "CT",
                PostalCode = "12345",
                Country = "USA"
            },
            Items = new List<CreateOrderItemDto>
            {
                new()
                {
                    ProductId = Guid.NewGuid(),
                    ProductName = "Contract Test Product",
                    UnitPrice = 20.00m,
                    Currency = "USD",
                    Quantity = 1
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/api/v1/orders", createOrderRequest);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResponse<OrderDto>>(content, _jsonOptions);

        return result!.Data!;
    }

    private static async Task<JsonSchema> LoadJsonSchema(string schemaFileName)
    {
        var schemaPath = Path.Combine("Schemas", schemaFileName);
        var schemaContent = await File.ReadAllTextAsync(schemaPath);
        return JsonSchema.FromText(schemaContent);
    }
}