using Microsoft.AspNetCore.Http.HttpResults;
using System.Text;
using System.Text.Json;
using System.Linq;
using System.Collections.Concurrent;
using ECommerceHub.ApiGateway.Services;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddSingleton<IEventMonitoringService, EventMonitoringService>();
builder.Services.AddHostedService<EventMonitoringHostedService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() 
    { 
        Title = "E-Commerce Hub API Gateway", 
        Version = "v1",
        Description = "API Gateway for E-Commerce Microservices"
    });
});

// Add HTTP client for proxying requests
builder.Services.AddHttpClient();

// Add health checks
builder.Services.AddHealthChecks();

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

// Demo flow tracking
var demoFlowTracking = new ConcurrentDictionary<string, DemoFlowStatus>();

// Cleanup old flows periodically
var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
_ = Task.Run(async () =>
{
    while (await timer.WaitForNextTickAsync())
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-30);
        var oldFlows = demoFlowTracking.Where(x => x.Value.StartedAt < cutoff).Select(x => x.Key).ToList();
        foreach (var key in oldFlows)
        {
            demoFlowTracking.TryRemove(key, out _);
        }
    }
});

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "E-Commerce Hub API Gateway V1");
    });
}

app.UseCors("AllowAll");

// Add Prometheus HTTP metrics middleware
app.UseHttpMetrics();

// Map health check endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/live");

// Map Prometheus metrics endpoint
app.MapMetrics();

// Service URLs from configuration or environment
var orderServiceUrl = builder.Configuration["Services:OrderService"] ?? "http://order-service:8080";
var stockServiceUrl = builder.Configuration["Services:StockService"] ?? "http://stock-service:8080";
var notificationServiceUrl = builder.Configuration["Services:NotificationService"] ?? "http://notification-service:8080";

// Order Service endpoints
app.MapPost("/api/orders", async (HttpClient httpClient, HttpRequest request) =>
{
    var body = await new StreamReader(request.Body).ReadToEndAsync();
    var frontendRequest = JsonSerializer.Deserialize<JsonElement>(body);
    
    // Transform frontend format to Order Service format
    var orderServiceRequest = new
    {
        customerId = frontendRequest.GetProperty("customerId").GetGuid(),
        customerInfo = new
        {
            firstName = "Customer",
            lastName = "User",
            email = frontendRequest.GetProperty("customerEmail").GetString(),
            phoneNumber = "+905551234567"
        },
        shippingAddress = frontendRequest.GetProperty("shippingAddress"),
        billingAddress = frontendRequest.TryGetProperty("billingAddress", out var billing) ? billing : (JsonElement?)null,
        orderItems = frontendRequest.GetProperty("items").EnumerateArray().Select(item => new
        {
            productId = item.GetProperty("productId").GetGuid(),
            productName = item.GetProperty("productName").GetString(),
            unitPrice = item.GetProperty("unitPrice").GetDecimal(),
            currency = "TRY",
            quantity = item.GetProperty("quantity").GetInt32()
        }).ToList()
    };
    
    var transformedBody = JsonSerializer.Serialize(orderServiceRequest);
    var content = new StringContent(transformedBody, Encoding.UTF8, "application/json");
    
    var response = await httpClient.PostAsync($"{orderServiceUrl}/api/v1/Orders", content);
    var responseContent = await response.Content.ReadAsStringAsync();
    
    if (response.IsSuccessStatusCode)
    {
        return Results.Ok(JsonSerializer.Deserialize<JsonElement>(responseContent));
    }
    else
    {
        // Return error details from the service
        if (!string.IsNullOrEmpty(responseContent))
        {
            try
            {
                var errorJson = JsonSerializer.Deserialize<JsonElement>(responseContent);
                return Results.Problem(
                    detail: errorJson.TryGetProperty("errors", out var errors) ? errors.ToString() : responseContent,
                    statusCode: (int)response.StatusCode
                );
            }
            catch
            {
                return Results.Problem(detail: responseContent, statusCode: (int)response.StatusCode);
            }
        }
        return Results.StatusCode((int)response.StatusCode);
    }
})
.WithName("CreateOrder")
.WithOpenApi(operation =>
{
    operation.Summary = "Create a new order";
    operation.Description = "Creates a new order and triggers stock reservation";
    return operation;
})
.Produces(201)
.Produces(400);

app.MapGet("/api/orders", async (HttpClient httpClient) =>
{
    var response = await httpClient.GetAsync($"{orderServiceUrl}/api/v1/Orders");
    var content = await response.Content.ReadAsStringAsync();
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(content))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("GetOrders")
.WithOpenApi(operation =>
{
    operation.Summary = "Get all orders";
    operation.Description = "Retrieves all orders with pagination support";
    return operation;
});

app.MapGet("/api/orders/{id}", async (Guid id, HttpClient httpClient) =>
{
    var response = await httpClient.GetAsync($"{orderServiceUrl}/api/v1/Orders/{id}");
    var content = await response.Content.ReadAsStringAsync();
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(content))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("GetOrderById")
.WithOpenApi(operation =>
{
    operation.Summary = "Get order by ID";
    operation.Description = "Retrieves a specific order by its ID";
    return operation;
});

app.MapPut("/api/orders/{id}/cancel", async (Guid id, HttpClient httpClient) =>
{
    var response = await httpClient.PutAsync($"{orderServiceUrl}/api/v1/Orders/{id}/cancel", null);
    var content = await response.Content.ReadAsStringAsync();
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(content))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("CancelOrder")
.WithOpenApi(operation =>
{
    operation.Summary = "Cancel an order";
    operation.Description = "Cancels an order and releases stock reservation";
    return operation;
});

// Stock Service endpoints
app.MapGet("/api/products", async (HttpClient httpClient) =>
{
    var response = await httpClient.GetAsync($"{stockServiceUrl}/api/Product");
    var content = await response.Content.ReadAsStringAsync();
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(content))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("GetProducts")
.WithOpenApi(operation =>
{
    operation.Summary = "Get all products";
    operation.Description = "Retrieves all products with their current stock levels";
    return operation;
});

app.MapGet("/api/products/{id}", async (Guid id, HttpClient httpClient) =>
{
    var response = await httpClient.GetAsync($"{stockServiceUrl}/api/Product/{id}");
    var content = await response.Content.ReadAsStringAsync();
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(content))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("GetProductById")
.WithOpenApi(operation =>
{
    operation.Summary = "Get product by ID";
    operation.Description = "Retrieves a specific product with its stock information";
    return operation;
});

app.MapPost("/api/products", async (HttpClient httpClient, HttpRequest request) =>
{
    var body = await new StreamReader(request.Body).ReadToEndAsync();
    var content = new StringContent(body, Encoding.UTF8, "application/json");
    
    var response = await httpClient.PostAsync($"{stockServiceUrl}/api/Product", content);
    var responseContent = await response.Content.ReadAsStringAsync();
    
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(responseContent))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("CreateProduct")
.WithOpenApi(operation =>
{
    operation.Summary = "Create a new product";
    operation.Description = "Creates a new product with initial stock";
    return operation;
});

app.MapPut("/api/products/{id}/stock", async (Guid id, HttpClient httpClient, HttpRequest request) =>
{
    var body = await new StreamReader(request.Body).ReadToEndAsync();
    var content = new StringContent(body, Encoding.UTF8, "application/json");
    
    var response = await httpClient.PutAsync($"{stockServiceUrl}/api/products/{id}/stock", content);
    var responseContent = await response.Content.ReadAsStringAsync();
    
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(responseContent))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("UpdateStock")
.WithOpenApi(operation =>
{
    operation.Summary = "Update product stock";
    operation.Description = "Updates the stock level for a product";
    return operation;
});

// Notification Service endpoints
app.MapPost("/api/notifications/send", async (HttpClient httpClient, HttpRequest request) =>
{
    var body = await new StreamReader(request.Body).ReadToEndAsync();
    var content = new StringContent(body, Encoding.UTF8, "application/json");
    
    var response = await httpClient.PostAsync($"{notificationServiceUrl}/api/notifications/send", content);
    var responseContent = await response.Content.ReadAsStringAsync();
    
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(responseContent))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("SendNotification")
.WithOpenApi(operation =>
{
    operation.Summary = "Send a notification";
    operation.Description = "Sends a notification via email, SMS, or push";
    return operation;
});

app.MapGet("/api/notifications", async (HttpClient httpClient) =>
{
    var response = await httpClient.GetAsync($"{notificationServiceUrl}/api/notifications");
    var content = await response.Content.ReadAsStringAsync();
    return response.IsSuccessStatusCode 
        ? Results.Ok(JsonSerializer.Deserialize<JsonElement>(content))
        : Results.StatusCode((int)response.StatusCode);
})
.WithName("GetNotifications")
.WithOpenApi(operation =>
{
    operation.Summary = "Get notification history";
    operation.Description = "Retrieves sent notifications history";
    return operation;
});

// Process Demo endpoints
app.MapPost("/api/demo/complete-order-flow", async (HttpClient httpClient) =>
{
    try
    {
        // Step 1: Create a product
        var product = new
        {
            name = "Demo Product",
            description = "A product for demonstration",
            price = 99.99,
            sku = $"DEMO-{Guid.NewGuid().ToString()[..8]}",
            initialStock = 100
        };
        
        var productContent = new StringContent(JsonSerializer.Serialize(product), Encoding.UTF8, "application/json");
        var productResponse = await httpClient.PostAsync($"{stockServiceUrl}/api/Product", productContent);
        
        if (!productResponse.IsSuccessStatusCode)
        {
            return Results.Problem($"Failed to create product. Stock Service returned: {productResponse.StatusCode}");
        }
        
        var productResult = await productResponse.Content.ReadAsStringAsync();
        
        if (string.IsNullOrWhiteSpace(productResult))
        {
            return Results.Problem("Stock Service returned empty response");
        }
        
        JsonElement createdProduct;
        try
        {
            createdProduct = JsonSerializer.Deserialize<JsonElement>(productResult);
        }
        catch (JsonException ex)
        {
            return Results.Problem($"Failed to parse product response: {ex.Message}. Response was: {productResult}");
        }
        
        var productId = createdProduct.GetProperty("data").GetProperty("id").GetString();
        
        // Step 2: Create an order
        var order = new
        {
            customerId = Guid.NewGuid(),
            customerInfo = new
            {
                firstName = "Demo",
                lastName = "User",
                email = "demo@example.com",
                phoneNumber = "+905551234567"
            },
            shippingAddress = new
            {
                street = "123 Demo Street",
                city = "Demo City",
                state = "DS",
                country = "Demo Country",
                postalCode = "12345"
            },
            orderItems = new[]
            {
                new
                {
                    productId = productId,
                    productName = product.name,
                    unitPrice = product.price,
                    currency = "TRY",
                    quantity = 2
                }
            }
        };
        
        var orderContent = new StringContent(JsonSerializer.Serialize(order), Encoding.UTF8, "application/json");
        var orderResponse = await httpClient.PostAsync($"{orderServiceUrl}/api/v1/Orders", orderContent);
        var orderResult = await orderResponse.Content.ReadAsStringAsync();
        
        return Results.Ok(new
        {
            message = "Complete order flow executed successfully",
            product = createdProduct,
            order = JsonSerializer.Deserialize<JsonElement>(orderResult)
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error in demo flow: {ex.Message}");
    }
})
.WithName("CompleteOrderFlow")
.WithOpenApi(operation =>
{
    operation.Summary = "Demo: Complete Order Flow";
    operation.Description = "Demonstrates the complete e-commerce flow: product creation, order placement, stock reservation, and notifications";
    return operation;
});

// Real-time demo flow with Server-Sent Events
app.MapGet("/api/demo/complete-order-flow-stream", async (HttpContext context, HttpClient httpClient) =>
{
    context.Response.Headers.Append("Content-Type", "text/event-stream");
    context.Response.Headers.Append("Cache-Control", "no-cache");
    context.Response.Headers.Append("Connection", "keep-alive");
    
    var response = context.Response;
    var writer = new StreamWriter(response.Body);
    
    async Task SendEvent(int step, string message, string status, object? data = null)
    {
        var eventData = new
        {
            step,
            message,
            status,
            timestamp = DateTime.UtcNow,
            data
        };
        
        await writer.WriteLineAsync($"data: {JsonSerializer.Serialize(eventData)}\n");
        await writer.FlushAsync();
    }
    
    try
    {
        // Step 1: Create a product
        await SendEvent(1, "Creating product with initial stock...", "in_progress");
        await Task.Delay(500); // Simulate processing
        
        var product = new
        {
            name = "Demo Product",
            description = "A product for demonstration",
            price = 99.99,
            sku = $"DEMO-{Guid.NewGuid().ToString()[..8]}",
            initialStock = 100
        };
        
        var productContent = new StringContent(JsonSerializer.Serialize(product), Encoding.UTF8, "application/json");
        var productResponse = await httpClient.PostAsync($"{stockServiceUrl}/api/Product", productContent);
        
        if (!productResponse.IsSuccessStatusCode)
        {
            await SendEvent(1, "Failed to create product", "error");
            return;
        }
        
        var productResult = await productResponse.Content.ReadAsStringAsync();
        var createdProduct = JsonSerializer.Deserialize<JsonElement>(productResult);
        var productId = createdProduct.GetProperty("data").GetProperty("id").GetString();
        
        await SendEvent(1, "Product created with initial stock", "completed", createdProduct);
        
        // Step 2: Create order
        await Task.Delay(300);
        await SendEvent(2, "Creating order and sending to Order Service...", "in_progress");
        await Task.Delay(800);
        
        var order = new
        {
            customerId = Guid.NewGuid(),
            customerInfo = new
            {
                firstName = "Demo",
                lastName = "User",
                email = "demo@example.com",
                phoneNumber = "+905551234567"
            },
            shippingAddress = new
            {
                street = "123 Demo Street",
                city = "Demo City",
                state = "DS",
                country = "Demo Country",
                postalCode = "12345"
            },
            orderItems = new[]
            {
                new
                {
                    productId = productId,
                    productName = product.name,
                    unitPrice = product.price,
                    currency = "TRY",
                    quantity = 2
                }
            }
        };
        
        var orderContent = new StringContent(JsonSerializer.Serialize(order), Encoding.UTF8, "application/json");
        var orderResponse = await httpClient.PostAsync($"{orderServiceUrl}/api/v1/Orders", orderContent);
        var orderResult = await orderResponse.Content.ReadAsStringAsync();
        var createdOrder = JsonSerializer.Deserialize<JsonElement>(orderResult);
        
        await SendEvent(2, "Order created and sent to Order Service", "completed", createdOrder);
        
        // This section is removed - real event handling is done through service monitoring below
        
    }
    catch (Exception ex)
    {
        await SendEvent(0, $"Error in demo flow: {ex.Message}", "error");
    }
    finally
    {
        await writer.WriteLineAsync("event: close\ndata: Stream closed\n");
        await writer.FlushAsync();
    }
})
.WithName("CompleteOrderFlowStream")
.WithOpenApi(operation =>
{
    operation.Summary = "Demo: Real-time Order Flow with SSE";
    operation.Description = "Demonstrates the complete e-commerce flow with real-time progress updates using Server-Sent Events";
    return operation;
});

// Real-time demo flow with actual service monitoring
app.MapGet("/api/demo/complete-order-flow-monitor", async (HttpContext context, HttpClient httpClient, IEventMonitoringService eventMonitoringService) =>
{
    context.Response.Headers.Append("Content-Type", "text/event-stream");
    context.Response.Headers.Append("Cache-Control", "no-cache");
    context.Response.Headers.Append("Connection", "keep-alive");
    
    var response = context.Response;
    var writer = new StreamWriter(response.Body);
    var flowId = Guid.NewGuid().ToString();
    
    var flowStatus = new DemoFlowStatus { FlowId = flowId };
    demoFlowTracking.TryAdd(flowId, flowStatus);
    
    async Task SendEvent(int step, string message, string status, object? data = null)
    {
        var flowEvent = new FlowEvent
        {
            Step = step,
            Message = message,
            Status = status,
            Data = data
        };
        
        flowStatus.Events.Add(flowEvent);
        flowStatus.LastCheckedStep = step;
        
        var eventData = new
        {
            step,
            message,
            status,
            timestamp = DateTime.UtcNow,
            data
        };
        
        await writer.WriteLineAsync($"data: {JsonSerializer.Serialize(eventData)}\n");
        await writer.FlushAsync();
    }
    
    try
    {
        // Step 1: Create a product
        await SendEvent(1, "Creating product with initial stock...", "in_progress");
        
        var product = new
        {
            name = "Demo Product",
            description = "A product for demonstration",
            price = 99.99,
            sku = $"DEMO-{Guid.NewGuid().ToString()[..8]}",
            initialStock = 100
        };
        
        var productContent = new StringContent(JsonSerializer.Serialize(product), Encoding.UTF8, "application/json");
        var productResponse = await httpClient.PostAsync($"{stockServiceUrl}/api/Product", productContent);
        
        if (!productResponse.IsSuccessStatusCode)
        {
            await SendEvent(1, "Failed to create product", "error");
            return;
        }
        
        var productResult = await productResponse.Content.ReadAsStringAsync();
        var createdProduct = JsonSerializer.Deserialize<JsonElement>(productResult);
        var productId = createdProduct.GetProperty("data").GetProperty("id").GetString();
        flowStatus.ProductId = productId;
        
        await SendEvent(1, "Product created with initial stock", "completed", createdProduct);
        
        // Step 2: Create order
        await SendEvent(2, "Creating order and sending to Order Service...", "in_progress");
        
        var order = new
        {
            customerId = Guid.NewGuid(),
            customerInfo = new
            {
                firstName = "Demo",
                lastName = "User",
                email = "demo@example.com",
                phoneNumber = "+905551234567"
            },
            shippingAddress = new
            {
                street = "123 Demo Street",
                city = "Demo City",
                state = "DS",
                country = "Demo Country",
                postalCode = "12345"
            },
            orderItems = new[]
            {
                new
                {
                    productId = productId,
                    productName = product.name,
                    unitPrice = product.price,
                    currency = "TRY",
                    quantity = 2
                }
            }
        };
        
        var orderContent = new StringContent(JsonSerializer.Serialize(order), Encoding.UTF8, "application/json");
        var orderResponse = await httpClient.PostAsync($"{orderServiceUrl}/api/v1/Orders", orderContent);
        var orderResult = await orderResponse.Content.ReadAsStringAsync();
        var createdOrder = JsonSerializer.Deserialize<JsonElement>(orderResult);
        
        if (orderResponse.IsSuccessStatusCode)
        {
            var orderId = createdOrder.GetProperty("data").GetProperty("id").GetString();
            flowStatus.OrderId = orderId;
            await SendEvent(2, "Order created and sent to Order Service", "completed", createdOrder);
            
            // Track this flow for event monitoring
            eventMonitoringService.TrackFlow(flowId, orderId ?? "", productId ?? "");
            
            // Step 3: Monitor for OrderCreated event
            await SendEvent(3, "Waiting for Order Service to publish OrderCreated event...", "in_progress");
            
            var maxAttempts = 30; // 30 seconds timeout
            var attempt = 0;
            var lastEventCount = 0;
            var processedEvents = new HashSet<string>();
            
            while (attempt < maxAttempts && !context.RequestAborted.IsCancellationRequested)
            {
                await Task.Delay(1000); // Check every second
                attempt++;
                
                // Get events for this flow
                var events = eventMonitoringService.GetEventsForFlow(flowId);
                
                if (events.Count > lastEventCount)
                {
                    // Process new events
                    for (int i = lastEventCount; i < events.Count; i++)
                    {
                        var evt = events[i];
                        var eventId = $"{evt.RoutingKey}_{evt.Timestamp:O}";
                        
                        if (!processedEvents.Contains(eventId))
                        {
                            processedEvents.Add(eventId);
                            
                            switch (evt.RoutingKey)
                            {
                                case "order.created":
                                    await SendEvent(3, "Order Service published OrderCreated event to RabbitMQ", "completed", evt.Data);
                                    await SendEvent(4, "Waiting for Stock Service to process reservation...", "in_progress");
                                    break;
                                    
                                case "stock.reserved":
                                    await SendEvent(4, "Stock Service successfully reserved stock", "completed", evt.Data);
                                    await SendEvent(5, "Stock Service published StockReserved event", "completed");
                                    await SendEvent(6, "Waiting for Order Service to confirm order...", "in_progress");
                                    break;
                                    
                                case "stock.reservation.failed":
                                    await SendEvent(4, "Stock Service failed to reserve stock", "error", evt.Data);
                                    await SendEvent(5, "Stock reservation failed - order will be cancelled", "error");
                                    break;
                                    
                                case "order.confirmed":
                                    await SendEvent(6, "Order Service confirmed the order", "completed", evt.Data);
                                    await SendEvent(7, "Waiting for Notification Service...", "in_progress");
                                    break;
                                    
                                case "order.cancelled":
                                    await SendEvent(6, "Order Service cancelled the order", "error", evt.Data);
                                    break;
                                    
                                case "notification.sent":
                                    await SendEvent(7, "Notification Service sent order confirmation email", "completed", evt.Data);
                                    
                                    // Final event
                                    await SendEvent(8, "Complete order flow executed successfully!", "completed", new
                                    {
                                        flowId,
                                        productId = flowStatus.ProductId,
                                        orderId = flowStatus.OrderId,
                                        totalDuration = $"{(DateTime.UtcNow - flowStatus.StartedAt).TotalSeconds:F1} seconds",
                                        eventsProcessed = events.Count
                                    });
                                    return;
                            }
                        }
                    }
                    lastEventCount = events.Count;
                }
                
                // Also check order status for fallback
                var statusResponse = await httpClient.GetAsync($"{orderServiceUrl}/api/v1/Orders/{orderId}");
                if (statusResponse.IsSuccessStatusCode)
                {
                    var statusResult = await statusResponse.Content.ReadAsStringAsync();
                    var orderData = JsonSerializer.Deserialize<JsonElement>(statusResult);
                    var currentStatus = orderData.GetProperty("data").GetProperty("status").GetInt32();
                    
                    // If order is confirmed but we didn't get events, simulate completion
                    if (currentStatus == 1 && events.Count == 0 && attempt > 5)
                    {
                        await SendEvent(3, "No events detected - using direct status check", "warning");
                        await SendEvent(4, "Order status shows stock reserved", "completed");
                        await SendEvent(5, "Order status shows confirmed", "completed");
                        await SendEvent(6, "Order confirmed via status check", "completed", orderData);
                        await SendEvent(7, "Notification assumed sent", "completed");
                        await SendEvent(8, "Order flow completed (fallback mode)", "completed", new
                        {
                            flowId,
                            productId = flowStatus.ProductId,
                            orderId = flowStatus.OrderId,
                            totalDuration = $"{(DateTime.UtcNow - flowStatus.StartedAt).TotalSeconds:F1} seconds",
                            mode = "fallback"
                        });
                        return;
                    }
                }
            }
            
            // Timeout
            if (!processedEvents.Any())
            {
                await SendEvent(3, "Timeout waiting for events - services may not be publishing to monitoring exchange", "error");
                await SendEvent(8, "Demo flow timed out", "error", new
                {
                    flowId,
                    message = "No events received. Ensure services are configured to publish to gateway.monitoring exchange."
                });
            }
        }
        else
        {
            await SendEvent(2, "Failed to create order", "error", createdOrder);
        }
    }
    catch (Exception ex)
    {
        await SendEvent(0, $"Error in demo flow: {ex.Message}", "error");
    }
    finally
    {
        await writer.WriteLineAsync("event: close\ndata: Stream closed\n");
        await writer.FlushAsync();
        demoFlowTracking.TryRemove(flowId, out _);
    }
})
.WithName("CompleteOrderFlowMonitor")
.WithOpenApi(operation =>
{
    operation.Summary = "Demo: Real-time Order Flow with Service Monitoring";
    operation.Description = "Demonstrates the complete e-commerce flow with actual service status monitoring";
    return operation;
});

// Serve static files for frontend
app.UseStaticFiles();
app.UseDefaultFiles();

// Fallback to index.html for SPA
app.MapFallbackToFile("index.html");

app.Run();

// Data models
public class DemoFlowStatus
{
    public string FlowId { get; set; } = Guid.NewGuid().ToString();
    public string? OrderId { get; set; }
    public string? ProductId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public List<FlowEvent> Events { get; set; } = new();
    public string CurrentStatus { get; set; } = "started";
    public int LastCheckedStep { get; set; } = 0;
}

public class FlowEvent
{
    public int Step { get; set; }
    public string Message { get; set; } = "";
    public string Status { get; set; } = "pending";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public object? Data { get; set; }
}