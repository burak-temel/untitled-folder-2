using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;
using Prometheus;

namespace ECommerceHub.OrderService.Application.Services;

/// <summary>
/// Service for recording business metrics related to orders using Prometheus
/// </summary>
public class OrderMetricsService : IOrderMetricsService
{
    // Order creation metrics
    private static readonly Counter OrdersCreatedTotal = Metrics
        .CreateCounter("orders_created_total", "Total number of orders created", new[] { "status" });
    
    private static readonly Histogram OrderValueHistogram = Metrics
        .CreateHistogram("order_value_amount", "Distribution of order values", new[] { "currency" });
    
    // Order status metrics
    private static readonly Counter OrderStatusChangesTotal = Metrics
        .CreateCounter("order_status_changes_total", "Total number of order status changes", 
            new[] { "from_status", "to_status" });
    
    // Processing time metrics
    private static readonly Histogram OrderProcessingDuration = Metrics
        .CreateHistogram("order_processing_duration_seconds", "Time spent processing orders", 
            new[] { "operation" });
    
    // Cancellation metrics
    private static readonly Counter OrdersCancelledTotal = Metrics
        .CreateCounter("orders_cancelled_total", "Total number of cancelled orders", new[] { "reason" });
    
    // Payment metrics
    private static readonly Counter PaymentProcessingTotal = Metrics
        .CreateCounter("payment_processing_total", "Total payment processing attempts", 
            new[] { "success", "payment_method" });
    
    // Stock reservation metrics
    private static readonly Counter StockReservationTotal = Metrics
        .CreateCounter("stock_reservations_total", "Total stock reservation attempts", new[] { "success" });
    
    private static readonly Histogram StockReservationItemsHistogram = Metrics
        .CreateHistogram("stock_reservation_items_count", "Number of items in stock reservations");
    
    // Stock availability check metrics
    private static readonly Counter StockCheckTotal = Metrics
        .CreateCounter("stock_checks_total", "Total stock availability checks", new[] { "success" });
    
    // Business metrics
    private static readonly Gauge ActiveOrdersCount = Metrics
        .CreateGauge("active_orders_count", "Current number of active orders");
    
    private static readonly Counter OrderItemsTotal = Metrics
        .CreateCounter("order_items_total", "Total number of order items processed");

    public void RecordOrderCreated(Order order)
    {
        OrdersCreatedTotal.WithLabels(order.Status.ToString()).Inc();
        OrderValueHistogram.WithLabels(order.TotalAmount.Currency).Observe((double)order.TotalAmount.Amount);
        OrderItemsTotal.Inc(order.OrderItems.Count);
        
        // Increment active orders for non-terminal statuses
        if (order.Status != OrderStatus.Delivered && order.Status != OrderStatus.Cancelled)
        {
            ActiveOrdersCount.Inc();
        }
    }

    public void RecordOrderStatusChanged(Order order, OrderStatus previousStatus, OrderStatus newStatus)
    {
        OrderStatusChangesTotal.WithLabels(previousStatus.ToString(), newStatus.ToString()).Inc();
        
        // Update active orders count based on status transitions
        var wasActive = previousStatus != OrderStatus.Delivered && previousStatus != OrderStatus.Cancelled;
        var isActive = newStatus != OrderStatus.Delivered && newStatus != OrderStatus.Cancelled;
        
        if (wasActive && !isActive)
        {
            ActiveOrdersCount.Dec();
        }
        else if (!wasActive && isActive)
        {
            ActiveOrdersCount.Inc();
        }
    }

    public void RecordOrderProcessingTime(string operation, TimeSpan duration)
    {
        OrderProcessingDuration.WithLabels(operation).Observe(duration.TotalSeconds);
    }

    public void RecordOrderCancelled(Order order, string reason)
    {
        // Normalize reason for metric labels
        var normalizedReason = NormalizeReason(reason);
        OrdersCancelledTotal.WithLabels(normalizedReason).Inc();
    }

    public void RecordPaymentProcessed(Order order, bool successful, string paymentMethod)
    {
        PaymentProcessingTotal.WithLabels(successful.ToString().ToLower(), paymentMethod).Inc();
    }

    public void RecordStockReservation(bool successful, int itemCount)
    {
        StockReservationTotal.WithLabels(successful.ToString().ToLower()).Inc();
        StockReservationItemsHistogram.Observe(itemCount);
    }

    public void RecordStockCheckCompleted(Order? order, bool successful)
    {
        StockCheckTotal.WithLabels(successful.ToString().ToLower()).Inc();
    }
    
    private static string NormalizeReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return "unspecified";
            
        // Convert to lowercase and limit length for better metric labels
        var normalized = reason.ToLowerInvariant().Trim();
        if (normalized.Length > 50)
            normalized = normalized[..50];
            
        // Replace spaces and special characters with underscores
        return System.Text.RegularExpressions.Regex.Replace(normalized, @"[^a-z0-9]", "_");
    }
}