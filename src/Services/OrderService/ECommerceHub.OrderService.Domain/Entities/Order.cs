using ECommerceHub.Shared.Domain.Entities;
using ECommerceHub.Shared.Domain.ValueObjects;
using ECommerceHub.OrderService.Domain.ValueObjects;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.OrderService.Domain.Events;

namespace ECommerceHub.OrderService.Domain.Entities;

/// <summary>
/// Order aggregate root representing a customer order
/// </summary>
public class Order : BaseEntity, IAggregateRoot
{
    private readonly List<OrderItem> _orderItems = new();

    /// <summary>
    /// Unique order number for customer reference
    /// </summary>
    public string OrderNumber { get; private set; }

    /// <summary>
    /// Customer identifier who placed the order
    /// </summary>
    public Guid CustomerId { get; private set; }

    /// <summary>
    /// Customer information
    /// </summary>
    public CustomerInfo CustomerInfo { get; private set; }

    /// <summary>
    /// Shipping address for the order
    /// </summary>
    public Address ShippingAddress { get; private set; }

    /// <summary>
    /// Billing address for the order
    /// </summary>
    public Address BillingAddress { get; private set; }

    /// <summary>
    /// Current status of the order
    /// </summary>
    public OrderStatus Status { get; set; }

    /// <summary>
    /// Total amount of the order
    /// </summary>
    public Money TotalAmount { get; private set; }

    /// <summary>
    /// Subtotal before taxes and shipping
    /// </summary>
    public Money SubTotal { get; private set; }

    /// <summary>
    /// Tax amount
    /// </summary>
    public Money TaxAmount { get; private set; }

    /// <summary>
    /// Shipping cost
    /// </summary>
    public Money ShippingAmount { get; private set; }

    /// <summary>
    /// Discount amount applied
    /// </summary>
    public Money DiscountAmount { get; private set; }

    /// <summary>
    /// Date when order was placed
    /// </summary>
    public DateTime OrderDate { get; private set; }

    /// <summary>
    /// Expected delivery date
    /// </summary>
    public DateTime? ExpectedDeliveryDate { get; private set; }

    /// <summary>
    /// Date when order was shipped
    /// </summary>
    public DateTime? ShippedDate { get; private set; }

    /// <summary>
    /// Date when order was delivered
    /// </summary>
    public DateTime? DeliveredDate { get; private set; }

    /// <summary>
    /// Date when order was cancelled
    /// </summary>
    public DateTime? CancelledDate { get; private set; }

    /// <summary>
    /// Reason for cancellation
    /// </summary>
    public string? CancellationReason { get; private set; }

    /// <summary>
    /// Order notes or special instructions
    /// </summary>
    public string? Notes { get; private set; }

    /// <summary>
    /// Tracking number for shipment
    /// </summary>
    public string? TrackingNumber { get; private set; }

    /// <summary>
    /// Payment status
    /// </summary>
    public PaymentStatus PaymentStatus { get; private set; }

    /// <summary>
    /// Payment method used
    /// </summary>
    public string? PaymentMethod { get; private set; }

    /// <summary>
    /// Payment transaction ID
    /// </summary>
    public string? PaymentTransactionId { get; private set; }

    /// <summary>
    /// Stock reservation ID from Stock Service
    /// </summary>
    public string? StockReservationId { get; set; }

    /// <summary>
    /// When the stock reservation expires
    /// </summary>
    public DateTime? StockReservationExpiresAt { get; set; }

    /// <summary>
    /// When stock availability check was completed
    /// </summary>
    public DateTime? StockCheckCompletedAt { get; set; }

    /// <summary>
    /// Whether stock is available for all order items
    /// </summary>
    public bool IsStockAvailable { get; set; }

    /// <summary>
    /// Reason for stock failure (if any)
    /// </summary>
    public string? StockFailureReason { get; set; }

    /// <summary>
    /// Read-only collection of order items
    /// </summary>
    public IReadOnlyList<OrderItem> OrderItems => _orderItems.AsReadOnly();

    // Private constructor for EF Core
    private Order() 
    {
        OrderNumber = string.Empty;
        CustomerInfo = null!;
        ShippingAddress = null!;
        BillingAddress = null!;
        TotalAmount = null!;
        SubTotal = null!;
        TaxAmount = null!;
        ShippingAmount = null!;
        DiscountAmount = null!;
    }

    /// <summary>
    /// Creates a new order
    /// </summary>
    public Order(
        string orderNumber,
        Guid customerId,
        CustomerInfo customerInfo,
        Address shippingAddress,
        Address? billingAddress = null,
        string? notes = null)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
            throw new ArgumentException("Order number cannot be empty", nameof(orderNumber));

        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer ID cannot be empty", nameof(customerId));

        OrderNumber = orderNumber;
        CustomerId = customerId;
        CustomerInfo = customerInfo ?? throw new ArgumentNullException(nameof(customerInfo));
        ShippingAddress = shippingAddress ?? throw new ArgumentNullException(nameof(shippingAddress));
        
        // Create a separate Address instance for billing if not provided
        // This ensures EF Core treats them as independent owned entities
        BillingAddress = billingAddress ?? CreateBillingAddressFromShipping(shippingAddress);
        Notes = notes;
        
        Status = OrderStatus.Pending;
        PaymentStatus = PaymentStatus.Pending;
        OrderDate = DateTime.UtcNow;
        
        // Initialize zero amounts - will be calculated when items are added
        // Use TRY as default currency for now (should be configurable)
        SubTotal = Money.Zero("TRY");
        TaxAmount = Money.Zero("TRY");
        ShippingAmount = Money.Zero("TRY");
        DiscountAmount = Money.Zero("TRY");
        TotalAmount = Money.Zero("TRY");

        // Raise domain event
        // AddDomainEvent(new OrderCreatedEvent(Id, OrderNumber, CustomerId, OrderDate));
    }

    /// <summary>
    /// Adds an item to the order
    /// </summary>
    public void AddItem(Guid productId, string productName, Money unitPrice, int quantity, string? productSku = null)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot add items to order in {Status} status");

        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        var existingItem = _orderItems.FirstOrDefault(x => x.ProductId == productId);
        if (existingItem != null)
        {
            existingItem.UpdateQuantity(existingItem.Quantity + quantity);
        }
        else
        {
            var orderItem = new OrderItem(productId, productName, unitPrice, quantity, productSku);
            _orderItems.Add(orderItem);
        }

        RecalculateAmounts();
    }

    /// <summary>
    /// Removes an item from the order
    /// </summary>
    public void RemoveItem(Guid productId)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot remove items from order in {Status} status");

        var item = _orderItems.FirstOrDefault(x => x.ProductId == productId);
        if (item != null)
        {
            _orderItems.Remove(item);
            RecalculateAmounts();
        }
    }

    /// <summary>
    /// Updates the quantity of an item
    /// </summary>
    public void UpdateItemQuantity(Guid productId, int newQuantity)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot update items in order with {Status} status");

        if (newQuantity <= 0)
        {
            RemoveItem(productId);
            return;
        }

        var item = _orderItems.FirstOrDefault(x => x.ProductId == productId);
        if (item == null)
            throw new InvalidOperationException($"Product {productId} not found in order");

        item.UpdateQuantity(newQuantity);
        RecalculateAmounts();
    }

    /// <summary>
    /// Confirms the order and sets it to confirmed status
    /// </summary>
    public void Confirm()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm order in {Status} status");

        if (!_orderItems.Any())
            throw new InvalidOperationException("Cannot confirm order without items");

        Status = OrderStatus.Confirmed;
        UpdateTimestamp();

        // Raise domain event
        // AddDomainEvent(new OrderConfirmedEvent(Id, OrderNumber, CustomerId, _orderItems.ToList()));
    }

    /// <summary>
    /// Ships the order
    /// </summary>
    public void Ship(string trackingNumber, DateTime? expectedDeliveryDate = null)
    {
        if (Status != OrderStatus.Confirmed)
            throw new InvalidOperationException($"Cannot ship order in {Status} status");

        if (string.IsNullOrWhiteSpace(trackingNumber))
            throw new ArgumentException("Tracking number is required", nameof(trackingNumber));

        Status = OrderStatus.Shipped;
        TrackingNumber = trackingNumber;
        ShippedDate = DateTime.UtcNow;
        ExpectedDeliveryDate = expectedDeliveryDate;
        UpdateTimestamp();

        // Raise domain event
        // AddDomainEvent(new OrderShippedEvent(Id, OrderNumber, TrackingNumber, ExpectedDeliveryDate));
    }

    /// <summary>
    /// Marks the order as delivered
    /// </summary>
    public void MarkAsDelivered()
    {
        if (Status != OrderStatus.Shipped)
            throw new InvalidOperationException($"Cannot deliver order in {Status} status");

        Status = OrderStatus.Delivered;
        DeliveredDate = DateTime.UtcNow;
        UpdateTimestamp();

        // Raise domain event
        // AddDomainEvent(new OrderDeliveredEvent(Id, OrderNumber, DeliveredDate.Value));
    }

    /// <summary>
    /// Cancels the order
    /// </summary>
    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Delivered)
            throw new InvalidOperationException("Cannot cancel delivered order");

        if (Status == OrderStatus.Cancelled)
            throw new InvalidOperationException("Order is already cancelled");

        Status = OrderStatus.Cancelled;
        CancellationReason = reason;
        CancelledDate = DateTime.UtcNow;
        UpdateTimestamp();

        // Raise domain event
        // AddDomainEvent(new OrderCancelledEvent(Id, OrderNumber, reason, CancelledDate.Value));
    }

    /// <summary>
    /// Updates payment information
    /// </summary>
    public void UpdatePayment(PaymentStatus paymentStatus, string? paymentMethod = null, string? transactionId = null)
    {
        PaymentStatus = paymentStatus;
        PaymentMethod = paymentMethod;
        PaymentTransactionId = transactionId;
        UpdateTimestamp();

        // Raise domain event based on payment status
        // if (paymentStatus == PaymentStatus.Paid)
        // {
        //     AddDomainEvent(new OrderPaymentCompletedEvent(Id, OrderNumber, TotalAmount, transactionId));
        // }
    }

    /// <summary>
    /// Sets shipping amount
    /// </summary>
    public void SetShippingAmount(Money shippingAmount)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot update shipping amount for order in {Status} status");

        ShippingAmount = shippingAmount ?? throw new ArgumentNullException(nameof(shippingAmount));
        RecalculateAmounts();
    }

    /// <summary>
    /// Applies discount
    /// </summary>
    public void ApplyDiscount(Money discountAmount)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot apply discount to order in {Status} status");

        if (discountAmount.IsNegative)
            throw new ArgumentException("Discount amount cannot be negative", nameof(discountAmount));

        DiscountAmount = discountAmount;
        RecalculateAmounts();
    }

    /// <summary>
    /// Sets tax amount
    /// </summary>
    public void SetTaxAmount(Money taxAmount)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot update tax amount for order in {Status} status");

        TaxAmount = taxAmount ?? throw new ArgumentNullException(nameof(taxAmount));
        RecalculateAmounts();
    }

    private void RecalculateAmounts()
    {
        // Use currency from first item or existing SubTotal currency
        var currency = _orderItems.FirstOrDefault()?.UnitPrice.Currency ?? SubTotal.Currency ?? "TRY";
        SubTotal = _orderItems.Aggregate(Money.Zero(currency), (sum, item) => sum + item.TotalPrice);
        TotalAmount = SubTotal + TaxAmount + ShippingAmount - DiscountAmount;
    }

    /// <summary>
    /// Creates a separate billing address instance from shipping address
    /// This ensures EF Core treats them as independent owned entities
    /// </summary>
    private static Address CreateBillingAddressFromShipping(Address shippingAddress)
    {
        return new Address(
            shippingAddress.Street,
            shippingAddress.City,
            shippingAddress.State,
            shippingAddress.PostalCode,
            shippingAddress.Country,
            shippingAddress.Street2);
    }
}