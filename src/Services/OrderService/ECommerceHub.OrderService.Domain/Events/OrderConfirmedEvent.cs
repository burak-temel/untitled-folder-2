using ECommerceHub.Shared.Domain.Events;
using ECommerceHub.OrderService.Domain.Entities;

namespace ECommerceHub.OrderService.Domain.Events;

/// <summary>
/// Domain event raised when an order is confirmed
/// </summary>
public sealed class OrderConfirmedEvent : BaseDomainEvent
{
    public Guid OrderId { get; }
    public string OrderNumber { get; }
    public Guid CustomerId { get; }
    public IReadOnlyList<OrderItemData> OrderItems { get; }

    public OrderConfirmedEvent(Guid orderId, string orderNumber, Guid customerId, List<OrderItem> orderItems)
    {
        OrderId = orderId;
        OrderNumber = orderNumber ?? throw new ArgumentNullException(nameof(orderNumber));
        CustomerId = customerId;
        OrderItems = orderItems?.Select(item => new OrderItemData(
            item.ProductId,
            item.ProductName,
            item.Quantity,
            item.UnitPrice.Amount,
            item.UnitPrice.Currency
        )).ToList() ?? throw new ArgumentNullException(nameof(orderItems));
    }
}

/// <summary>
/// Data transfer object for order item information in events
/// </summary>
public sealed record OrderItemData(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    string Currency
);