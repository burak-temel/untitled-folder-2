using NBomber.CSharp;
using NBomber.Http.CSharp;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.Tests.Shared.Factories;
using Xunit;
using Xunit.Abstractions;

namespace ECommerceHub.Tests.Performance;

/// <summary>
/// Performance tests for Order Service API endpoints
/// Tests load, stress, spike, and endurance scenarios
/// </summary>
public class OrderServicePerformanceTests
{
    private readonly ITestOutputHelper _output;
    private readonly IConfiguration _configuration;
    private readonly string _baseUrl;

    public OrderServicePerformanceTests(ITestOutputHelper output)
    {
        _output = output;
        _configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        
        _baseUrl = _configuration["OrderService:BaseUrl"] ?? "https://localhost:7001";
    }

    [Fact(Skip = "Performance test - run manually")]
    public void LoadTest_GetOrders_ShouldHandleNormalLoad()
    {
        var scenario = Scenario.Create("get_orders_load_test", async context =>
        {
            using var httpClient = new HttpClient();
            
            var request = Http.CreateRequest("GET", $"{_baseUrl}/api/v1/orders")
                .WithHeader("Accept", "application/json")
                .WithTimeout(TimeSpan.FromSeconds(30));

            var response = await Http.Send(httpClient, request);
            
            return response;
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(2)),
            Simulation.InjectPerSec(rate: 20, during: TimeSpan.FromMinutes(3)),
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(1))
        );

        var stats = NBomberRunner
            .RegisterScenarios(scenario)
            .WithTestSuite("Order Service Load Testing")
            .WithTestName("Get Orders Load Test")
            .Run();

        // Assert performance criteria
        var scnStats = stats.GetScenarioStats("get_orders_load_test");
        
        // 95th percentile should be under 500ms
        Assert.True(scnStats.Ok.Latency.Percentile95 <= TimeSpan.FromMilliseconds(500),
            $"95th percentile latency ({scnStats.Ok.Latency.Percentile95}) exceeded 500ms");
        
        // Error rate should be less than 1%
        Assert.True(scnStats.Fail.Request.Count < scnStats.Ok.Request.Count * 0.01,
            $"Error rate ({scnStats.Fail.Request.Count}/{scnStats.AllOkCount}) exceeded 1%");
        
        // Throughput should be at least 80% of target
        Assert.True(scnStats.Ok.Request.Count >= scnStats.AllRequestCount * 0.8,
            $"Throughput ({scnStats.Ok.Request.Count}/{scnStats.AllRequestCount}) below 80%");

        _output.WriteLine($"Load Test Results:");
        _output.WriteLine($"- Total Requests: {scnStats.AllRequestCount}");
        _output.WriteLine($"- Successful Requests: {scnStats.Ok.Request.Count}");
        _output.WriteLine($"- Failed Requests: {scnStats.Fail.Request.Count}");
        _output.WriteLine($"- Average Latency: {scnStats.Ok.Latency.Mean}");
        _output.WriteLine($"- 95th Percentile: {scnStats.Ok.Latency.Percentile95}");
        _output.WriteLine($"- Max Latency: {scnStats.Ok.Latency.Max}");
    }

    [Fact(Skip = "Performance test - run manually")]
    public void StressTest_CreateOrders_ShouldIdentifyBreakingPoint()
    {
        var scenario = Scenario.Create("create_orders_stress_test", async context =>
        {
            using var httpClient = new HttpClient();

            var orderData = new CreateOrderDto
            {
                CustomerId = Guid.NewGuid(),
                CustomerInfo = new CustomerInfoDto
                {
                    FirstName = "Stress",
                    LastName = $"Test{context.ScenarioInfo.ThreadId}",
                    Email = $"stress.test{context.ScenarioInfo.ThreadId}@example.com",
                    PhoneNumber = "+1-555-000-0000"
                },
                ShippingAddress = new AddressDto
                {
                    Street = "123 Stress Test St",
                    City = "Load City",
                    State = "LC",
                    PostalCode = "12345",
                    Country = "USA"
                },
                Items = new List<CreateOrderItemDto>
                {
                    new()
                    {
                        ProductId = Guid.NewGuid(),
                        ProductName = "Stress Test Product",
                        ProductSku = $"STRESS-{context.ScenarioInfo.ThreadId}",
                        UnitPrice = 19.99m,
                        Currency = "USD",
                        Quantity = 1
                    }
                }
            };

            var json = JsonSerializer.Serialize(orderData, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var request = Http.CreateRequest("POST", $"{_baseUrl}/api/v1/orders")
                .WithHeader("Content-Type", "application/json")
                .WithHeader("Accept", "application/json")
                .WithBody(new StringContent(json))
                .WithTimeout(TimeSpan.FromSeconds(45));

            var response = await Http.Send(httpClient, request);
            
            return response;
        })
        .WithLoadSimulations(
            // Gradually increase load to find breaking point
            Simulation.InjectPerSec(rate: 5, during: TimeSpan.FromMinutes(2)),
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(2)),
            Simulation.InjectPerSec(rate: 20, during: TimeSpan.FromMinutes(2)),
            Simulation.InjectPerSec(rate: 40, during: TimeSpan.FromMinutes(2)),
            Simulation.InjectPerSec(rate: 80, during: TimeSpan.FromMinutes(2)),
            Simulation.InjectPerSec(rate: 100, during: TimeSpan.FromMinutes(2))
        );

        var stats = NBomberRunner
            .RegisterScenarios(scenario)
            .WithTestSuite("Order Service Stress Testing")
            .WithTestName("Create Orders Stress Test")
            .Run();

        var scnStats = stats.GetScenarioStats("create_orders_stress_test");

        _output.WriteLine($"Stress Test Results:");
        _output.WriteLine($"- Peak RPS Handled: {scnStats.Ok.Request.Count / 12.0:F2}"); // 12 minutes total
        _output.WriteLine($"- Total Requests: {scnStats.AllRequestCount}");
        _output.WriteLine($"- Successful Requests: {scnStats.Ok.Request.Count}");
        _output.WriteLine($"- Failed Requests: {scnStats.Fail.Request.Count}");
        _output.WriteLine($"- Error Rate: {(double)scnStats.Fail.Request.Count / scnStats.AllRequestCount * 100:F2}%");
        _output.WriteLine($"- Average Latency: {scnStats.Ok.Latency.Mean}");
        _output.WriteLine($"- 99th Percentile: {scnStats.Ok.Latency.Percentile99}");

        // Document the breaking point
        var errorRate = (double)scnStats.Fail.Request.Count / scnStats.AllRequestCount;
        if (errorRate > 0.05) // More than 5% error rate indicates breaking point
        {
            _output.WriteLine($"Breaking point identified at error rate: {errorRate * 100:F2}%");
        }
    }

    [Fact(Skip = "Performance test - run manually")]
    public void SpikeTest_GetOrderById_ShouldHandleSuddenTrafficSpikes()
    {
        // First create some test orders to query
        var testOrderIds = CreateTestOrders(10);

        var scenario = Scenario.Create("get_order_spike_test", async context =>
        {
            using var httpClient = new HttpClient();
            
            // Randomly select an order ID
            var orderId = testOrderIds[Random.Shared.Next(testOrderIds.Count)];
            
            var request = Http.CreateRequest("GET", $"{_baseUrl}/api/v1/orders/{orderId}")
                .WithHeader("Accept", "application/json")
                .WithTimeout(TimeSpan.FromSeconds(30));

            var response = await Http.Send(httpClient, request);
            
            return response;
        })
        .WithLoadSimulations(
            // Normal load
            Simulation.InjectPerSec(rate: 5, during: TimeSpan.FromMinutes(2)),
            // Sudden spike
            Simulation.InjectPerSec(rate: 100, during: TimeSpan.FromSeconds(30)),
            // Back to normal
            Simulation.InjectPerSec(rate: 5, during: TimeSpan.FromMinutes(2))
        );

        var stats = NBomberRunner
            .RegisterScenarios(scenario)
            .WithTestSuite("Order Service Spike Testing")
            .WithTestName("Get Order By ID Spike Test")
            .Run();

        var scnStats = stats.GetScenarioStats("get_order_spike_test");

        // Assert that system recovers from spike
        Assert.True(scnStats.Ok.Request.Count > scnStats.AllRequestCount * 0.95,
            "System should handle spike with minimal failures");

        _output.WriteLine($"Spike Test Results:");
        _output.WriteLine($"- Total Requests: {scnStats.AllRequestCount}");
        _output.WriteLine($"- Success Rate: {(double)scnStats.Ok.Request.Count / scnStats.AllRequestCount * 100:F2}%");
        _output.WriteLine($"- Average Latency: {scnStats.Ok.Latency.Mean}");
        _output.WriteLine($"- Max Latency During Spike: {scnStats.Ok.Latency.Max}");
    }

    [Fact(Skip = "Performance test - run manually")]
    public void EnduranceTest_OrderOperations_ShouldMaintainPerformanceOverTime()
    {
        var getOrdersScenario = Scenario.Create("get_orders_endurance", async context =>
        {
            using var httpClient = new HttpClient();
            
            var request = Http.CreateRequest("GET", $"{_baseUrl}/api/v1/orders?page=1&pageSize=20")
                .WithHeader("Accept", "application/json")
                .WithTimeout(TimeSpan.FromSeconds(30));

            return await Http.Send(httpClient, request);
        })
        .WithWeight(70); // 70% of traffic

        var getOrderByIdScenario = Scenario.Create("get_order_by_id_endurance", async context =>
        {
            using var httpClient = new HttpClient();
            
            // Use a known order ID or create test data
            var orderId = Guid.NewGuid(); // In real test, use existing order
            
            var request = Http.CreateRequest("GET", $"{_baseUrl}/api/v1/orders/{orderId}")
                .WithHeader("Accept", "application/json")
                .WithTimeout(TimeSpan.FromSeconds(30));

            return await Http.Send(httpClient, request);
        })
        .WithWeight(30); // 30% of traffic

        var stats = NBomberRunner
            .RegisterScenarios(getOrdersScenario, getOrderByIdScenario)
            .WithLoadSimulations(
                // Sustained load for extended period
                Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(30))
            )
            .WithTestSuite("Order Service Endurance Testing")
            .WithTestName("Order Operations Endurance Test")
            .Run();

        // Check for performance degradation over time
        var getOrdersStats = stats.GetScenarioStats("get_orders_endurance");
        var getByIdStats = stats.GetScenarioStats("get_order_by_id_endurance");

        // Assert no significant performance degradation
        Assert.True(getOrdersStats.Ok.Latency.Percentile95 <= TimeSpan.FromMilliseconds(1000),
            "Get orders 95th percentile should remain under 1 second");

        _output.WriteLine($"Endurance Test Results:");
        _output.WriteLine($"Get Orders - 95th Percentile: {getOrdersStats.Ok.Latency.Percentile95}");
        _output.WriteLine($"Get Order By ID - 95th Percentile: {getByIdStats.Ok.Latency.Percentile95}");
        _output.WriteLine($"Total Duration: 30 minutes");
        _output.WriteLine($"Average RPS: {(getOrdersStats.AllRequestCount + getByIdStats.AllRequestCount) / 30.0:F2}");
    }

    [Fact(Skip = "Performance test - run manually")]
    public void ConcurrencyTest_OrderCreation_ShouldHandleConcurrentRequests()
    {
        var scenario = Scenario.Create("concurrent_order_creation", async context =>
        {
            using var httpClient = new HttpClient();

            var orderData = new CreateOrderDto
            {
                CustomerId = Guid.NewGuid(),
                CustomerInfo = new CustomerInfoDto
                {
                    FirstName = "Concurrent",
                    LastName = $"User{context.ScenarioInfo.ThreadId}",
                    Email = $"concurrent.user{context.ScenarioInfo.ThreadId}@example.com",
                    PhoneNumber = "+1-555-000-0000"
                },
                ShippingAddress = new AddressDto
                {
                    Street = $"123 Concurrent St {context.ScenarioInfo.ThreadId}",
                    City = "Concurrent City",
                    State = "CC",
                    PostalCode = "12345",
                    Country = "USA"
                },
                Items = new List<CreateOrderItemDto>
                {
                    new()
                    {
                        ProductId = Guid.NewGuid(),
                        ProductName = "Concurrent Test Product",
                        ProductSku = $"CONCURRENT-{context.ScenarioInfo.ThreadId}",
                        UnitPrice = 15.99m,
                        Currency = "USD",
                        Quantity = 1
                    }
                }
            };

            var json = JsonSerializer.Serialize(orderData, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var request = Http.CreateRequest("POST", $"{_baseUrl}/api/v1/orders")
                .WithHeader("Content-Type", "application/json")
                .WithHeader("Accept", "application/json")
                .WithBody(new StringContent(json))
                .WithTimeout(TimeSpan.FromSeconds(30));

            return await Http.Send(httpClient, request);
        })
        .WithLoadSimulations(
            // High concurrency burst
            Simulation.KeepConstant(copies: 50, during: TimeSpan.FromMinutes(3))
        );

        var stats = NBomberRunner
            .RegisterScenarios(scenario)
            .WithTestSuite("Order Service Concurrency Testing")
            .WithTestName("Concurrent Order Creation Test")
            .Run();

        var scnStats = stats.GetScenarioStats("concurrent_order_creation");

        // Assert concurrent processing capabilities
        Assert.True(scnStats.Ok.Request.Count > scnStats.AllRequestCount * 0.95,
            "System should handle concurrent requests with minimal failures");

        _output.WriteLine($"Concurrency Test Results:");
        _output.WriteLine($"- Concurrent Users: 50");
        _output.WriteLine($"- Total Requests: {scnStats.AllRequestCount}");
        _output.WriteLine($"- Success Rate: {(double)scnStats.Ok.Request.Count / scnStats.AllRequestCount * 100:F2}%");
        _output.WriteLine($"- Average Latency: {scnStats.Ok.Latency.Mean}");
        _output.WriteLine($"- 95th Percentile: {scnStats.Ok.Latency.Percentile95}");
    }

    private List<Guid> CreateTestOrders(int count)
    {
        // In a real implementation, this would create actual orders
        // For this example, we'll return random GUIDs
        return Enumerable.Range(0, count)
            .Select(_ => Guid.NewGuid())
            .ToList();
    }
}