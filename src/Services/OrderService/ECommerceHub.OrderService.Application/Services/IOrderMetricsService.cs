using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;

namespace ECommerceHub.OrderService.Application.Services;

/// <summary>
/// Service for recording business metrics related to orders
/// </summary>
public interface IOrderMetricsService
{
    /// <summary>
    /// Records when an order is created
    /// </summary>
    void RecordOrderCreated(Order order);
    
    /// <summary>
    /// Records when an order status changes
    /// </summary>
    void RecordOrderStatusChanged(Order order, OrderStatus previousStatus, OrderStatus newStatus);
    
    /// <summary>
    /// Records order processing time
    /// </summary>
    void RecordOrderProcessingTime(string operation, TimeSpan duration);
    
    /// <summary>
    /// Records when an order is cancelled
    /// </summary>
    void RecordOrderCancelled(Order order, string reason);
    
    /// <summary>
    /// Records payment processing metrics
    /// </summary>
    void RecordPaymentProcessed(Order order, bool successful, string paymentMethod);
    
    /// <summary>
    /// Records stock reservation metrics
    /// </summary>
    void RecordStockReservation(bool successful, int itemCount);
    
    /// <summary>
    /// Records stock availability check completion
    /// </summary>
    void RecordStockCheckCompleted(Order? order, bool successful);
}