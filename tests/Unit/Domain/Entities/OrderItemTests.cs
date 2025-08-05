using FluentAssertions;
using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.Tests.Shared.Factories;
using ECommerceHub.Shared.Domain.ValueObjects;
using Xunit;

namespace ECommerceHub.OrderService.Tests.Unit.Domain.Entities;

/// <summary>
/// Unit tests for OrderItem entity
/// Tests cover constructor validation, quantity updates, and discount application
/// </summary>
public class OrderItemTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateOrderItem()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var productName = "Test Product";
        var unitPrice = new Money(25.50m, "USD");
        var quantity = 3;
        var productSku = "SKU123";

        // Act
        var orderItem = new OrderItem(productId, productName, unitPrice, quantity, productSku);

        // Assert
        orderItem.ProductId.Should().Be(productId);
        orderItem.ProductName.Should().Be(productName);
        orderItem.UnitPrice.Should().Be(unitPrice);
        orderItem.Quantity.Should().Be(quantity);
        orderItem.ProductSku.Should().Be(productSku);
        orderItem.DiscountAmount.Amount.Should().Be(0);
        orderItem.TotalPrice.Should().Be(unitPrice * quantity);
    }

    [Fact]
    public void Constructor_WithoutProductSku_ShouldCreateOrderItemWithNullSku()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var productName = "Test Product";
        var unitPrice = new Money(10.00m, "USD");
        var quantity = 2;

        // Act
        var orderItem = new OrderItem(productId, productName, unitPrice, quantity);

        // Assert
        orderItem.ProductSku.Should().BeNull();
        orderItem.TotalPrice.Amount.Should().Be(20.00m);
    }

    [Fact]
    public void Constructor_WithEmptyProductId_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new OrderItem(
            Guid.Empty,
            "Product",
            new Money(10, "USD"),
            1);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Product ID cannot be empty*");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Constructor_WithInvalidProductName_ShouldThrowArgumentException(string invalidProductName)
    {
        // Arrange & Act
        var act = () => new OrderItem(
            Guid.NewGuid(),
            invalidProductName,
            new Money(10, "USD"),
            1);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Product name cannot be empty*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-5)]
    public void Constructor_WithInvalidQuantity_ShouldThrowArgumentException(int invalidQuantity)
    {
        // Arrange & Act
        var act = () => new OrderItem(
            Guid.NewGuid(),
            "Product",
            new Money(10, "USD"),
            invalidQuantity);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Quantity must be positive*");
    }

    [Fact]
    public void Constructor_WithNullUnitPrice_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new OrderItem(
            Guid.NewGuid(),
            "Product",
            null!,
            1);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("unitPrice");
    }

    [Fact]
    public void Constructor_WithWhitespaceProductName_ShouldTrimProductName()
    {
        // Arrange
        var productName = "  Test Product  ";

        // Act
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(productName: productName);

        // Assert
        orderItem.ProductName.Should().Be("Test Product");
    }

    [Fact]
    public void Constructor_WithWhitespaceProductSku_ShouldTrimProductSku()
    {
        // Arrange
        var productSku = "  SKU123  ";

        // Act
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(productSku: productSku);

        // Assert
        orderItem.ProductSku.Should().Be("SKU123");
    }

    #endregion

    #region Quantity Update Tests

    [Fact]
    public void UpdateQuantity_WithValidQuantity_ShouldUpdateQuantity()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(quantity: 2);
        var newQuantity = 5;

        // Act
        orderItem.UpdateQuantity(newQuantity);

        // Assert
        orderItem.Quantity.Should().Be(newQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public void UpdateQuantity_WithInvalidQuantity_ShouldThrowArgumentException(int invalidQuantity)
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem();

        // Act
        var act = () => orderItem.UpdateQuantity(invalidQuantity);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Quantity must be positive*");
    }

    #endregion

    #region Unit Price Update Tests

    [Fact]
    public void UpdateUnitPrice_WithValidPrice_ShouldUpdateUnitPrice()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: new Money(10.00m, "USD"),
            quantity: 2);
        var newUnitPrice = new Money(15.00m, "USD");

        // Act
        orderItem.UpdateUnitPrice(newUnitPrice);

        // Assert
        orderItem.UnitPrice.Should().Be(newUnitPrice);
        orderItem.TotalPrice.Amount.Should().Be(30.00m); // 15 * 2
    }

    [Fact]
    public void UpdateUnitPrice_WithNullPrice_ShouldThrowArgumentNullException()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem();

        // Act
        var act = () => orderItem.UpdateUnitPrice(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("newUnitPrice");
    }

    #endregion

    #region Discount Tests

    [Fact]
    public void ApplyDiscount_WithValidDiscount_ShouldApplyDiscount()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: new Money(20.00m, "USD"),
            quantity: 2);
        var discountAmount = new Money(5.00m, "USD");

        // Act
        orderItem.ApplyDiscount(discountAmount);

        // Assert
        orderItem.DiscountAmount.Should().Be(discountAmount);
        orderItem.TotalPrice.Amount.Should().Be(35.00m); // (20 * 2) - 5
    }

    [Fact]
    public void ApplyDiscount_WithNullDiscount_ShouldThrowArgumentNullException()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem();

        // Act
        var act = () => orderItem.ApplyDiscount(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("discountAmount");
    }

    [Fact]
    public void ApplyDiscount_WithNegativeDiscount_ShouldThrowArgumentException()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem();
        var negativeDiscount = new Money(-5.00m, "USD");

        // Act
        var act = () => orderItem.ApplyDiscount(negativeDiscount);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Discount amount cannot be negative*");
    }

    [Fact]
    public void ApplyDiscount_WithDifferentCurrency_ShouldThrowArgumentException()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: new Money(20.00m, "USD"));
        var discountInDifferentCurrency = new Money(5.00m, "EUR");

        // Act
        var act = () => orderItem.ApplyDiscount(discountInDifferentCurrency);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Discount currency must match unit price currency*");
    }

    [Fact]
    public void ApplyDiscount_ExceedingTotalPrice_ShouldThrowArgumentException()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: new Money(10.00m, "USD"),
            quantity: 2);
        var excessiveDiscount = new Money(25.00m, "USD"); // More than 10 * 2 = 20

        // Act
        var act = () => orderItem.ApplyDiscount(excessiveDiscount);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Discount amount cannot exceed total item price*");
    }

    #endregion

    #region Total Price Calculation Tests

    [Fact]
    public void TotalPrice_WithoutDiscount_ShouldCalculateCorrectly()
    {
        // Arrange
        var unitPrice = new Money(12.50m, "USD");
        var quantity = 4;
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: unitPrice,
            quantity: quantity);

        // Act
        var totalPrice = orderItem.TotalPrice;

        // Assert
        totalPrice.Amount.Should().Be(50.00m); // 12.50 * 4
    }

    [Fact]
    public void TotalPrice_WithDiscount_ShouldCalculateCorrectly()
    {
        // Arrange
        var unitPrice = new Money(25.00m, "USD");
        var quantity = 3;
        var discountAmount = new Money(10.00m, "USD");
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: unitPrice,
            quantity: quantity);

        // Act
        orderItem.ApplyDiscount(discountAmount);
        var totalPrice = orderItem.TotalPrice;

        // Assert
        totalPrice.Amount.Should().Be(65.00m); // (25 * 3) - 10
    }

    [Fact]
    public void TotalPrice_AfterQuantityUpdate_ShouldRecalculate()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: new Money(15.00m, "USD"),
            quantity: 2);
        orderItem.ApplyDiscount(new Money(5.00m, "USD"));

        // Act
        orderItem.UpdateQuantity(4);

        // Assert
        orderItem.TotalPrice.Amount.Should().Be(55.00m); // (15 * 4) - 5
    }

    [Fact]
    public void TotalPrice_AfterPriceUpdate_ShouldRecalculate()
    {
        // Arrange
        var orderItem = OrderTestDataFactory.CreateValidOrderItem(
            unitPrice: new Money(10.00m, "USD"),
            quantity: 3);
        orderItem.ApplyDiscount(new Money(5.00m, "USD"));

        // Act
        orderItem.UpdateUnitPrice(new Money(20.00m, "USD"));

        // Assert
        orderItem.TotalPrice.Amount.Should().Be(55.00m); // (20 * 3) - 5
    }

    #endregion
}