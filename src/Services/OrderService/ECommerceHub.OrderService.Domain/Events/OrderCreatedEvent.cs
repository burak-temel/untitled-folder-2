using ECommerceHub.Shared.Domain.Events;

namespace ECommerceHub.OrderService.Domain.Events;

/// <summary>
/// Domain event raised when a new order is created
/// </summary>
public sealed class OrderCreatedEvent : BaseDomainEvent
{
    public Guid OrderId { get; }
    public string OrderNumber { get; }
    public Guid CustomerId { get; }
    public DateTime OrderDate { get; }

    public OrderCreatedEvent(Guid orderId, string orderNumber, Guid customerId, DateTime orderDate)
    {
        OrderId = orderId;
        OrderNumber = orderNumber ?? throw new ArgumentNullException(nameof(orderNumber));
        CustomerId = customerId;
        OrderDate = orderDate;
    }
}