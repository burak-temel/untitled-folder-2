using FluentAssertions;
using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;
using ECommerceHub.Tests.Shared.Factories;
using Xunit;

namespace ECommerceHub.StockService.Tests.Unit.Domain.Entities;

/// <summary>
/// Unit tests for StockItem entity
/// Tests cover stock operations, reservations, and business rules
/// </summary>
public class StockItemTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateStockItem()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var initialQuantity = 100;
        var reorderLevel = 10;
        var reorderQuantity = 50;
        var location = "A1-B2";
        var expiryDate = DateTime.UtcNow.AddDays(30);
        var batchNumber = "BATCH001";

        // Act
        var stockItem = new StockItem(
            productId,
            warehouseId,
            initialQuantity,
            reorderLevel,
            reorderQuantity,
            location,
            expiryDate,
            batchNumber);

        // Assert
        stockItem.ProductId.Should().Be(productId);
        stockItem.WarehouseId.Should().Be(warehouseId);
        stockItem.QuantityAvailable.Should().Be(initialQuantity);
        stockItem.QuantityReserved.Should().Be(0);
        stockItem.ReorderLevel.Should().Be(reorderLevel);
        stockItem.ReorderQuantity.Should().Be(reorderQuantity);
        stockItem.Location.Should().Be(location);
        stockItem.ExpiryDate.Should().Be(expiryDate);
        stockItem.BatchNumber.Should().Be(batchNumber);
        stockItem.TotalQuantity.Should().Be(initialQuantity);
    }

    [Fact]
    public void Constructor_WithMinimalParameters_ShouldCreateStockItemWithDefaults()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        // Act
        var stockItem = new StockItem(productId, warehouseId);

        // Assert
        stockItem.ProductId.Should().Be(productId);
        stockItem.WarehouseId.Should().Be(warehouseId);
        stockItem.QuantityAvailable.Should().Be(0);
        stockItem.QuantityReserved.Should().Be(0);
        stockItem.ReorderLevel.Should().Be(0);
        stockItem.ReorderQuantity.Should().Be(0);
        stockItem.Location.Should().BeNull();
        stockItem.ExpiryDate.Should().BeNull();
        stockItem.BatchNumber.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyProductId_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new StockItem(Guid.Empty, Guid.NewGuid());

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Product ID cannot be empty*");
    }

    [Fact]
    public void Constructor_WithEmptyWarehouseId_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new StockItem(Guid.NewGuid(), Guid.Empty);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Warehouse ID cannot be empty*");
    }

    [Fact]
    public void Constructor_WithNegativeInitialQuantity_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new StockItem(Guid.NewGuid(), Guid.NewGuid(), -10);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Initial quantity cannot be negative*");
    }

    [Fact]
    public void Constructor_WithNegativeReorderLevel_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new StockItem(Guid.NewGuid(), Guid.NewGuid(), 100, -5);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Reorder level cannot be negative*");
    }

    [Fact]
    public void Constructor_WithPastExpiryDate_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new StockItem(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100,
            10,
            50,
            null,
            DateTime.UtcNow.AddDays(-1));

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Expiry date must be in the future*");
    }

    #endregion

    #region Add Stock Tests

    [Fact]
    public void AddStock_WithValidQuantity_ShouldIncreaseAvailableQuantity()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 50);
        var addQuantity = 25;

        // Act
        stockItem.AddStock(addQuantity, "REF001", "Stock received");

        // Assert
        stockItem.QuantityAvailable.Should().Be(75);
        stockItem.StockMovements.Should().HaveCount(1);
        var movement = stockItem.StockMovements.First();
        movement.MovementType.Should().Be(StockMovementType.Received);
        movement.Quantity.Should().Be(addQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void AddStock_WithInvalidQuantity_ShouldThrowArgumentException(int invalidQuantity)
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();

        // Act
        var act = () => stockItem.AddStock(invalidQuantity);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Quantity must be positive*");
    }

    #endregion

    #region Remove Stock Tests

    [Fact]
    public void RemoveStock_WithValidQuantity_ShouldDecreaseAvailableQuantity()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        var removeQuantity = 30;

        // Act
        stockItem.RemoveStock(removeQuantity, "ORD001", "Order fulfilled");

        // Assert
        stockItem.QuantityAvailable.Should().Be(70);
        stockItem.StockMovements.Should().HaveCount(1);
        var movement = stockItem.StockMovements.First();
        movement.MovementType.Should().Be(StockMovementType.Sold);
        movement.Quantity.Should().Be(-removeQuantity);
    }

    [Fact]
    public void RemoveStock_MoreThanAvailable_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 50);

        // Act
        var act = () => stockItem.RemoveStock(60);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Insufficient stock. Available: 50, Requested: 60*");
    }

    #endregion

    #region Reserve Stock Tests

    [Fact]
    public void ReserveStock_WithValidQuantity_ShouldMoveFromAvailableToReserved()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        var reserveQuantity = 25;

        // Act
        stockItem.ReserveStock(reserveQuantity, "ORD001");

        // Assert
        stockItem.QuantityAvailable.Should().Be(75);
        stockItem.QuantityReserved.Should().Be(25);
        stockItem.TotalQuantity.Should().Be(100);
        stockItem.StockMovements.Should().HaveCount(1);
        var movement = stockItem.StockMovements.First();
        movement.MovementType.Should().Be(StockMovementType.Reserved);
        movement.Quantity.Should().Be(-reserveQuantity);
    }

    [Fact]
    public void ReserveStock_MoreThanAvailable_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 30);

        // Act
        var act = () => stockItem.ReserveStock(40);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Insufficient stock to reserve. Available: 30, Requested: 40*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void ReserveStock_WithInvalidQuantity_ShouldThrowArgumentException(int invalidQuantity)
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();

        // Act
        var act = () => stockItem.ReserveStock(invalidQuantity);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Quantity must be positive*");
    }

    #endregion

    #region Release Reservation Tests

    [Fact]
    public void ReleaseReservation_WithValidQuantity_ShouldMoveFromReservedToAvailable()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        stockItem.ReserveStock(30, "ORD001");

        // Act
        stockItem.ReleaseReservation(20, "ORD001");

        // Assert
        stockItem.QuantityAvailable.Should().Be(90); // 70 + 20
        stockItem.QuantityReserved.Should().Be(10); // 30 - 20
        stockItem.TotalQuantity.Should().Be(100);
        stockItem.StockMovements.Should().HaveCount(2);
        var releaseMovement = stockItem.StockMovements.Last();
        releaseMovement.MovementType.Should().Be(StockMovementType.ReservationReleased);
        releaseMovement.Quantity.Should().Be(20);
    }

    [Fact]
    public void ReleaseReservation_MoreThanReserved_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        stockItem.ReserveStock(20, "ORD001");

        // Act
        var act = () => stockItem.ReleaseReservation(30);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot release more than reserved. Reserved: 20, Requested: 30*");
    }

    #endregion

    #region Confirm Sale Tests

    [Fact]
    public void ConfirmSale_WithValidQuantity_ShouldRemoveFromReserved()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        stockItem.ReserveStock(30, "ORD001");

        // Act
        stockItem.ConfirmSale(25, "ORD001");

        // Assert
        stockItem.QuantityAvailable.Should().Be(70);
        stockItem.QuantityReserved.Should().Be(5); // 30 - 25
        stockItem.TotalQuantity.Should().Be(75); // 70 + 5
        stockItem.StockMovements.Should().HaveCount(2);
        var saleMovement = stockItem.StockMovements.Last();
        saleMovement.MovementType.Should().Be(StockMovementType.Sold);
        saleMovement.Quantity.Should().Be(-25);
    }

    [Fact]
    public void ConfirmSale_MoreThanReserved_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        stockItem.ReserveStock(15, "ORD001");

        // Act
        var act = () => stockItem.ConfirmSale(20);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot confirm sale of more than reserved. Reserved: 15, Requested: 20*");
    }

    #endregion

    #region Adjust Stock Tests

    [Fact]
    public void AdjustStock_WithValidQuantity_ShouldAdjustAvailableQuantity()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        var newQuantity = 120;

        // Act
        stockItem.AdjustStock(newQuantity, "INV001", "Inventory correction");

        // Assert
        stockItem.QuantityAvailable.Should().Be(newQuantity);
        stockItem.StockMovements.Should().HaveCount(1);
        var movement = stockItem.StockMovements.First();
        movement.MovementType.Should().Be(StockMovementType.Adjustment);
        movement.Quantity.Should().Be(20); // 120 - 100
    }

    [Fact]
    public void AdjustStock_WithNegativeQuantity_ShouldThrowArgumentException()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();

        // Act
        var act = () => stockItem.AdjustStock(-10);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*New quantity cannot be negative*");
    }

    #endregion

    #region Update Methods Tests

    [Fact]
    public void UpdateReorderParameters_WithValidValues_ShouldUpdateParameters()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();
        var newReorderLevel = 20;
        var newReorderQuantity = 100;

        // Act
        stockItem.UpdateReorderParameters(newReorderLevel, newReorderQuantity);

        // Assert
        stockItem.ReorderLevel.Should().Be(newReorderLevel);
        stockItem.ReorderQuantity.Should().Be(newReorderQuantity);
    }

    [Fact]
    public void UpdateLocation_WithValidLocation_ShouldUpdateLocation()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();
        var newLocation = "B2-C3";

        // Act
        stockItem.UpdateLocation(newLocation);

        // Assert
        stockItem.Location.Should().Be(newLocation);
    }

    [Fact]
    public void UpdateLocation_WithWhitespace_ShouldTrimLocation()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();

        // Act
        stockItem.UpdateLocation("  B2-C3  ");

        // Assert
        stockItem.Location.Should().Be("B2-C3");
    }

    [Fact]
    public void UpdateBatchInfo_WithValidData_ShouldUpdateBatchInfo()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();
        var newExpiryDate = DateTime.UtcNow.AddDays(60);
        var newBatchNumber = "BATCH002";

        // Act
        stockItem.UpdateBatchInfo(newExpiryDate, newBatchNumber);

        // Assert
        stockItem.ExpiryDate.Should().Be(newExpiryDate);
        stockItem.BatchNumber.Should().Be(newBatchNumber);
    }

    [Fact]
    public void UpdateBatchInfo_WithPastExpiryDate_ShouldThrowArgumentException()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();

        // Act
        var act = () => stockItem.UpdateBatchInfo(DateTime.UtcNow.AddDays(-1), "BATCH002");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Expiry date must be in the future*");
    }

    #endregion

    #region Stock Take Tests

    [Fact]
    public void RecordStockTake_WithMatchingQuantity_ShouldUpdateDateOnly()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        var movementCountBefore = stockItem.StockMovements.Count;

        // Act
        stockItem.RecordStockTake(100, "TAKE001");

        // Assert
        stockItem.LastStockTakeDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        stockItem.QuantityAvailable.Should().Be(100);
        stockItem.StockMovements.Should().HaveCount(movementCountBefore); // No adjustment movement
    }

    [Fact]
    public void RecordStockTake_WithDifferentQuantity_ShouldAdjustStock()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 100);
        var actualQuantity = 95;

        // Act
        stockItem.RecordStockTake(actualQuantity, "TAKE001");

        // Assert
        stockItem.LastStockTakeDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        stockItem.QuantityAvailable.Should().Be(actualQuantity);
        stockItem.StockMovements.Should().HaveCount(1);
        var movement = stockItem.StockMovements.First();
        movement.MovementType.Should().Be(StockMovementType.Adjustment);
        movement.Quantity.Should().Be(-5); // 95 - 100
    }

    #endregion

    #region Business Logic Tests

    [Fact]
    public void IsBelowReorderLevel_WhenBelowLevel_ShouldReturnTrue()
    {
        // Arrange
        var stockItem = StockTestDataFactory.Builder()
            .WithQuantity(5)
            .WithReorderParameters(10, 50)
            .Build();

        // Act
        var result = stockItem.IsBelowReorderLevel();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBelowReorderLevel_WhenAtLevel_ShouldReturnTrue()
    {
        // Arrange
        var stockItem = StockTestDataFactory.Builder()
            .WithQuantity(10)
            .WithReorderParameters(10, 50)
            .Build();

        // Act
        var result = stockItem.IsBelowReorderLevel();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBelowReorderLevel_WhenAboveLevel_ShouldReturnFalse()
    {
        // Arrange
        var stockItem = StockTestDataFactory.Builder()
            .WithQuantity(15)
            .WithReorderParameters(10, 50)
            .Build();

        // Act
        var result = stockItem.IsBelowReorderLevel();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsExpired_WithPastExpiryDate_ShouldReturnTrue()
    {
        // Arrange
        var stockItem = StockTestDataFactory.Builder()
            .AsExpired()
            .Build();

        // Act
        var result = stockItem.IsExpired();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsExpired_WithFutureExpiryDate_ShouldReturnFalse()
    {
        // Arrange
        var stockItem = StockTestDataFactory.Builder()
            .WithExpiryDate(DateTime.UtcNow.AddDays(30))
            .Build();

        // Act
        var result = stockItem.IsExpired();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsExpired_WithNoExpiryDate_ShouldReturnFalse()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem();

        // Act
        var result = stockItem.IsExpired();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsExpiringSoon_WithNearExpiryDate_ShouldReturnTrue()
    {
        // Arrange
        var stockItem = StockTestDataFactory.Builder()
            .AsExpiringSoon(5)
            .Build();

        // Act
        var result = stockItem.IsExpiringSoon(10); // Within 10 days

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsExpiringSoon_WithDistantExpiryDate_ShouldReturnFalse()
    {
        // Arrange
        var stockItem = StockTestDataFactory.Builder()
            .WithExpiryDate(DateTime.UtcNow.AddDays(60))
            .Build();

        // Act
        var result = stockItem.IsExpiringSoon(30);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Complex Scenarios Tests

    [Fact]
    public void ComplexStockOperations_ShouldMaintainConsistency()
    {
        // Arrange
        var stockItem = StockTestDataFactory.CreateValidStockItem(initialQuantity: 1000);

        // Act - Simulate complex operations
        stockItem.AddStock(200, "REC001", "Received shipment");           // 1200 available
        stockItem.ReserveStock(300, "ORD001");                           // 900 available, 300 reserved
        stockItem.ReserveStock(150, "ORD002");                           // 750 available, 450 reserved
        stockItem.ConfirmSale(200, "ORD001");                            // 750 available, 250 reserved (ORD001: 100 left, ORD002: 150)
        stockItem.ReleaseReservation(50, "ORD002");                      // 800 available, 200 reserved
        stockItem.RemoveStock(100, "DMG001", "Damaged goods");           // 700 available, 200 reserved
        stockItem.AdjustStock(720, "INV001", "Inventory adjustment");    // 720 available, 200 reserved

        // Assert
        stockItem.QuantityAvailable.Should().Be(720);
        stockItem.QuantityReserved.Should().Be(200);
        stockItem.TotalQuantity.Should().Be(920);
        stockItem.StockMovements.Should().HaveCount(7);

        // Verify movement types
        var movements = stockItem.StockMovements.ToList();
        movements[0].MovementType.Should().Be(StockMovementType.Received);
        movements[1].MovementType.Should().Be(StockMovementType.Reserved);
        movements[2].MovementType.Should().Be(StockMovementType.Reserved);
        movements[3].MovementType.Should().Be(StockMovementType.Sold);
        movements[4].MovementType.Should().Be(StockMovementType.ReservationReleased);
        movements[5].MovementType.Should().Be(StockMovementType.Sold);
        movements[6].MovementType.Should().Be(StockMovementType.Adjustment);
    }

    #endregion
}