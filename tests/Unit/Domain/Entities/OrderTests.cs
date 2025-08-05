using FluentAssertions;
using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.Tests.Shared.Factories;
using ECommerceHub.Shared.Domain.ValueObjects;
using Xunit;

namespace ECommerceHub.OrderService.Tests.Unit.Domain.Entities;

/// <summary>
/// Unit tests for Order entity following the AAA pattern
/// Tests cover business logic, validation rules, and state transitions
/// </summary>
public class OrderTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateOrder()
    {
        // Arrange
        var orderNumber = OrderTestDataFactory.GenerateOrderNumber();
        var customerId = Guid.NewGuid();
        var customerInfo = OrderTestDataFactory.CreateValidCustomerInfo();
        var shippingAddress = OrderTestDataFactory.CreateValidAddress();
        var notes = "Test order notes";

        // Act
        var order = new Order(orderNumber, customerId, customerInfo, shippingAddress, notes: notes);

        // Assert
        order.OrderNumber.Should().Be(orderNumber);
        order.CustomerId.Should().Be(customerId);
        order.CustomerInfo.Should().Be(customerInfo);
        order.ShippingAddress.Should().Be(shippingAddress);
        order.BillingAddress.Should().BeEquivalentTo(shippingAddress); // Default to shipping address values
        order.Notes.Should().Be(notes);
        order.Status.Should().Be(OrderStatus.Pending);
        order.PaymentStatus.Should().Be(PaymentStatus.Pending);
        order.OrderDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        order.OrderItems.Should().BeEmpty();
        order.TotalAmount.Amount.Should().Be(0);
        order.SubTotal.Amount.Should().Be(0);
    }

    [Fact]
    public void Constructor_WithSeparateBillingAddress_ShouldUseBillingAddress()
    {
        // Arrange
        var shippingAddress = OrderTestDataFactory.CreateValidAddress();
        var billingAddress = OrderTestDataFactory.CreateValidAddress();

        // Act
        var order = OrderTestDataFactory.CreateValidOrder(
            shippingAddress: shippingAddress,
            billingAddress: billingAddress);

        // Assert
        order.ShippingAddress.Should().Be(shippingAddress);
        order.BillingAddress.Should().Be(billingAddress);
    }

    [Fact] 
    public void Constructor_WithoutBillingAddress_ShouldCreateSeparateInstancesForEfTracking()
    {
        // Arrange
        var shippingAddress = OrderTestDataFactory.CreateValidAddress();

        // Act
        var order = OrderTestDataFactory.CreateValidOrder(shippingAddress: shippingAddress);

        // Assert
        order.ShippingAddress.Should().Be(shippingAddress);
        order.BillingAddress.Should().BeEquivalentTo(shippingAddress); // Same values
        order.BillingAddress.Should().NotBeSameAs(shippingAddress); // But different instances for EF
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Constructor_WithInvalidOrderNumber_ShouldThrowArgumentException(string invalidOrderNumber)
    {
        // Arrange & Act
        var act = () => new Order(
            invalidOrderNumber,
            Guid.NewGuid(),
            OrderTestDataFactory.CreateValidCustomerInfo(),
            OrderTestDataFactory.CreateValidAddress());

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Order number cannot be empty*");
    }

    [Fact]
    public void Constructor_WithEmptyCustomerId_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new Order(
            OrderTestDataFactory.GenerateOrderNumber(),
            Guid.Empty,
            OrderTestDataFactory.CreateValidCustomerInfo(),
            OrderTestDataFactory.CreateValidAddress());

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Customer ID cannot be empty*");
    }

    [Fact]
    public void Constructor_WithNullCustomerInfo_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new Order(
            OrderTestDataFactory.GenerateOrderNumber(),
            Guid.NewGuid(),
            null!,
            OrderTestDataFactory.CreateValidAddress());

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("customerInfo");
    }

    [Fact]
    public void Constructor_WithNullShippingAddress_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new Order(
            OrderTestDataFactory.GenerateOrderNumber(),
            Guid.NewGuid(),
            OrderTestDataFactory.CreateValidCustomerInfo(),
            null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("shippingAddress");
    }

    #endregion

    #region Add Item Tests

    [Fact]
    public void AddItem_WithValidParameters_ShouldAddItemAndRecalculateAmounts()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var productId = Guid.NewGuid();
        var productName = "Test Product";
        var unitPrice = new Money(10.00m, "USD");
        var quantity = 2;

        // Act
        order.AddItem(productId, productName, unitPrice, quantity);

        // Assert
        order.OrderItems.Should().HaveCount(1);
        var addedItem = order.OrderItems.First();
        addedItem.ProductId.Should().Be(productId);
        addedItem.ProductName.Should().Be(productName);
        addedItem.UnitPrice.Should().Be(unitPrice);
        addedItem.Quantity.Should().Be(quantity);
        order.SubTotal.Amount.Should().Be(20.00m);
        order.TotalAmount.Amount.Should().Be(20.00m);
    }

    [Fact]
    public void AddItem_WithExistingProduct_ShouldUpdateQuantity()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var productId = Guid.NewGuid();
        var productName = "Test Product";
        var unitPrice = new Money(10.00m, "USD");

        order.AddItem(productId, productName, unitPrice, 2);

        // Act
        order.AddItem(productId, productName, unitPrice, 3);

        // Assert
        order.OrderItems.Should().HaveCount(1);
        var item = order.OrderItems.First();
        item.Quantity.Should().Be(5); // 2 + 3
        order.SubTotal.Amount.Should().Be(50.00m);
    }

    [Fact]
    public void AddItem_WhenOrderNotPending_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        order.Confirm(); // Change status to Confirmed

        // Act
        var act = () => order.AddItem(Guid.NewGuid(), "Product", new Money(10, "USD"), 1);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot add items to order in Confirmed status*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithInvalidQuantity_ShouldThrowArgumentException(int invalidQuantity)
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();

        // Act
        var act = () => order.AddItem(
            Guid.NewGuid(),
            "Product",
            new Money(10, "USD"),
            invalidQuantity);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Quantity must be positive*");
    }

    #endregion

    #region Remove Item Tests

    [Fact]
    public void RemoveItem_WithExistingProduct_ShouldRemoveItemAndRecalculateAmounts()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var productId = Guid.NewGuid();
        order.AddItem(productId, "Product", new Money(10, "USD"), 2);

        // Act
        order.RemoveItem(productId);

        // Assert
        order.OrderItems.Should().BeEmpty();
        order.SubTotal.Amount.Should().Be(0);
        order.TotalAmount.Amount.Should().Be(0);
    }

    [Fact]
    public void RemoveItem_WithNonExistentProduct_ShouldNotThrow()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();

        // Act
        var act = () => order.RemoveItem(Guid.NewGuid());

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void RemoveItem_WhenOrderNotPending_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var productId = Guid.NewGuid();
        order.AddItem(productId, "Product", new Money(10, "USD"), 2);
        order.Confirm();

        // Act
        var act = () => order.RemoveItem(productId);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot remove items from order in Confirmed status*");
    }

    #endregion

    #region Update Item Quantity Tests

    [Fact]
    public void UpdateItemQuantity_WithValidQuantity_ShouldUpdateQuantityAndRecalculateAmounts()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var productId = Guid.NewGuid();
        order.AddItem(productId, "Product", new Money(10, "USD"), 2);

        // Act
        order.UpdateItemQuantity(productId, 5);

        // Assert
        var item = order.OrderItems.First();
        item.Quantity.Should().Be(5);
        order.SubTotal.Amount.Should().Be(50);
        order.TotalAmount.Amount.Should().Be(50);
    }

    [Fact]
    public void UpdateItemQuantity_WithZeroQuantity_ShouldRemoveItem()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var productId = Guid.NewGuid();
        order.AddItem(productId, "Product", new Money(10, "USD"), 2);

        // Act
        order.UpdateItemQuantity(productId, 0);

        // Assert
        order.OrderItems.Should().BeEmpty();
        order.SubTotal.Amount.Should().Be(0);
    }

    [Fact]
    public void UpdateItemQuantity_WithNegativeQuantity_ShouldRemoveItem()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var productId = Guid.NewGuid();
        order.AddItem(productId, "Product", new Money(10, "USD"), 2);

        // Act
        order.UpdateItemQuantity(productId, -1);

        // Assert
        order.OrderItems.Should().BeEmpty();
    }

    [Fact]
    public void UpdateItemQuantity_WithNonExistentProduct_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();

        // Act
        var act = () => order.UpdateItemQuantity(Guid.NewGuid(), 5);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Product * not found in order*");
    }

    #endregion

    #region Order Status Transition Tests

    [Fact]
    public void Confirm_WhenPendingWithItems_ShouldChangeStatusToConfirmed()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(2)
            .Build();

        // Act
        order.Confirm();

        // Assert
        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Confirm_WhenNotPending_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(1)
            .Build();
        order.Confirm(); // First confirmation

        // Act
        var act = () => order.Confirm();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot confirm order in Confirmed status*");
    }

    [Fact]
    public void Confirm_WithoutItems_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();

        // Act
        var act = () => order.Confirm();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot confirm order without items*");
    }

    [Fact]
    public void Ship_WhenConfirmed_ShouldChangeStatusToShipped()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(1)
            .Build();
        order.Confirm();
        var trackingNumber = "TRK123456";
        var expectedDelivery = DateTime.UtcNow.AddDays(3);

        // Act
        order.Ship(trackingNumber, expectedDelivery);

        // Assert
        order.Status.Should().Be(OrderStatus.Shipped);
        order.TrackingNumber.Should().Be(trackingNumber);
        order.ShippedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        order.ExpectedDeliveryDate.Should().Be(expectedDelivery);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Ship_WithInvalidTrackingNumber_ShouldThrowArgumentException(string invalidTrackingNumber)
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(1)
            .Build();
        order.Confirm();

        // Act
        var act = () => order.Ship(invalidTrackingNumber);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Tracking number is required*");
    }

    [Fact]
    public void MarkAsDelivered_WhenShipped_ShouldChangeStatusToDelivered()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(1)
            .Build();
        order.Confirm();
        order.Ship("TRK123");

        // Act
        order.MarkAsDelivered();

        // Assert
        order.Status.Should().Be(OrderStatus.Delivered);
        order.DeliveredDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Cancel_WhenNotDelivered_ShouldChangeStatusToCancelled()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var reason = "Customer requested cancellation";

        // Act
        order.Cancel(reason);

        // Assert
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.CancellationReason.Should().Be(reason);
        order.CancelledDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Cancel_WhenDelivered_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(1)
            .Build();
        order.Confirm();
        order.Ship("TRK123");
        order.MarkAsDelivered();

        // Act
        var act = () => order.Cancel("Test reason");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot cancel delivered order*");
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        order.Cancel("First cancellation");

        // Act
        var act = () => order.Cancel("Second cancellation");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Order is already cancelled*");
    }

    #endregion

    #region Payment Tests

    [Fact]
    public void UpdatePayment_WithValidParameters_ShouldUpdatePaymentInformation()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var paymentMethod = "Credit Card";
        var transactionId = "TXN123456";

        // Act
        order.UpdatePayment(PaymentStatus.Paid, paymentMethod, transactionId);

        // Assert
        order.PaymentStatus.Should().Be(PaymentStatus.Paid);
        order.PaymentMethod.Should().Be(paymentMethod);
        order.PaymentTransactionId.Should().Be(transactionId);
    }

    #endregion

    #region Amount Calculation Tests

    [Fact]
    public void SetShippingAmount_WhenPending_ShouldUpdateTotalAmount()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(2)
            .Build();
        var shippingAmount = new Money(15.00m, "USD");

        // Act
        order.SetShippingAmount(shippingAmount);

        // Assert
        order.ShippingAmount.Should().Be(shippingAmount);
        order.TotalAmount.Should().Be(order.SubTotal + shippingAmount);
    }

    [Fact]
    public void SetTaxAmount_WhenPending_ShouldUpdateTotalAmount()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(2)
            .Build();
        var taxAmount = new Money(5.00m, "USD");

        // Act
        order.SetTaxAmount(taxAmount);

        // Assert
        order.TaxAmount.Should().Be(taxAmount);
        order.TotalAmount.Should().Be(order.SubTotal + taxAmount);
    }

    [Fact]
    public void ApplyDiscount_WhenPending_ShouldUpdateTotalAmount()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithRandomItems(2)
            .Build();
        var discountAmount = new Money(10.00m, "USD");

        // Act
        order.ApplyDiscount(discountAmount);

        // Assert
        order.DiscountAmount.Should().Be(discountAmount);
        order.TotalAmount.Should().Be(order.SubTotal - discountAmount);
    }

    [Fact]
    public void ApplyDiscount_WithNegativeAmount_ShouldThrowArgumentException()
    {
        // Arrange
        var order = OrderTestDataFactory.CreateValidOrder();
        var negativeDiscount = new Money(-10.00m, "USD");

        // Act
        var act = () => order.ApplyDiscount(negativeDiscount);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Discount amount cannot be negative*");
    }

    [Fact]
    public void TotalAmountCalculation_WithAllComponents_ShouldCalculateCorrectly()
    {
        // Arrange
        var order = OrderTestDataFactory.Builder()
            .WithItem(Guid.NewGuid(), "Product 1", new Money(20.00m, "USD"), 2)
            .WithItem(Guid.NewGuid(), "Product 2", new Money(15.00m, "USD"), 1)
            .WithShippingAmount(new Money(10.00m, "USD"))
            .WithTaxAmount(new Money(5.50m, "USD"))
            .WithDiscountAmount(new Money(7.50m, "USD"))
            .Build();

        // Assert
        // SubTotal: (20 * 2) + (15 * 1) = 55
        // Total: 55 + 10 + 5.50 - 7.50 = 63
        order.SubTotal.Amount.Should().Be(55.00m);
        order.TotalAmount.Amount.Should().Be(63.00m);
    }

    #endregion
}