using FluentAssertions;
using ECommerceHub.Shared.Domain.ValueObjects;
using Xunit;

namespace ECommerceHub.OrderService.Tests.Unit.Domain.ValueObjects;

/// <summary>
/// Unit tests for Money value object
/// Tests cover creation, arithmetic operations, comparisons, and validation
/// </summary>
public class MoneyTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidAmountAndCurrency_ShouldCreateMoney()
    {
        // Arrange
        var amount = 123.45m;
        var currency = "USD";

        // Act
        var money = new Money(amount, currency);

        // Assert
        money.Amount.Should().Be(amount);
        money.Currency.Should().Be(currency);
    }

    [Fact]
    public void Constructor_WithNegativeAmount_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => new Money(-10.00m, "USD");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Amount cannot be negative*");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Constructor_WithInvalidCurrency_ShouldThrowArgumentException(string invalidCurrency)
    {
        // Arrange & Act
        var act = () => new Money(100.00m, invalidCurrency);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Currency cannot be null or empty*");
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDA")]
    [InlineData("$")]
    public void Constructor_WithInvalidCurrencyLength_ShouldThrowArgumentException(string invalidCurrency)
    {
        // Arrange & Act
        var act = () => new Money(100.00m, invalidCurrency);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Currency must be a 3-letter ISO code*");
    }

    [Fact]
    public void Constructor_WithLowercaseCurrency_ShouldConvertToUppercase()
    {
        // Arrange & Act
        var money = new Money(100.00m, "usd");

        // Assert
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void Constructor_WithDecimalPrecision_ShouldRoundToTwoDecimals()
    {
        // Arrange & Act
        var money = new Money(123.456789m, "USD");

        // Assert
        money.Amount.Should().Be(123.46m);
    }

    #endregion

    #region Zero Money Tests

    [Fact]
    public void Zero_WithValidCurrency_ShouldCreateZeroMoney()
    {
        // Arrange & Act
        var zeroMoney = Money.Zero("EUR");

        // Assert
        zeroMoney.Amount.Should().Be(0);
        zeroMoney.Currency.Should().Be("EUR");
        zeroMoney.IsZero.Should().BeTrue();
    }

    #endregion

    #region Arithmetic Operations Tests

    [Fact]
    public void Add_WithSameCurrency_ShouldReturnCorrectSum()
    {
        // Arrange
        var money1 = new Money(100.50m, "USD");
        var money2 = new Money(200.25m, "USD");

        // Act
        var result = money1.Add(money2);

        // Assert
        result.Amount.Should().Be(300.75m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Add_WithDifferentCurrencies_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(200.00m, "EUR");

        // Act
        var act = () => money1.Add(money2);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot add different currencies: USD and EUR*");
    }

    [Fact]
    public void Subtract_WithSameCurrency_ShouldReturnCorrectDifference()
    {
        // Arrange
        var money1 = new Money(300.75m, "USD");
        var money2 = new Money(100.25m, "USD");

        // Act
        var result = money1.Subtract(money2);

        // Assert
        result.Amount.Should().Be(200.50m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Subtract_WithDifferentCurrencies_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var money1 = new Money(300.00m, "USD");
        var money2 = new Money(100.00m, "EUR");

        // Act
        var act = () => money1.Subtract(money2);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot subtract different currencies: USD and EUR*");
    }

    [Fact]
    public void Multiply_WithPositiveFactor_ShouldReturnCorrectProduct()
    {
        // Arrange
        var money = new Money(25.50m, "USD");
        var factor = 3;

        // Act
        var result = money.Multiply(factor);

        // Assert
        result.Amount.Should().Be(76.50m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Multiply_WithDecimalFactor_ShouldReturnCorrectProduct()
    {
        // Arrange
        var money = new Money(100.00m, "USD");
        var factor = 0.15m;

        // Act
        var result = money.Multiply(factor);

        // Assert
        result.Amount.Should().Be(15.00m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Divide_WithValidDivisor_ShouldReturnCorrectQuotient()
    {
        // Arrange
        var money = new Money(100.00m, "USD");
        var divisor = 4;

        // Act
        var result = money.Divide(divisor);

        // Assert
        result.Amount.Should().Be(25.00m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Divide_WithZeroDivisor_ShouldThrowDivideByZeroException()
    {
        // Arrange
        var money = new Money(100.00m, "USD");

        // Act
        var act = () => money.Divide(0);

        // Assert
        act.Should().Throw<DivideByZeroException>()
            .WithMessage("*Cannot divide by zero*");
    }

    #endregion

    #region Operator Overloading Tests

    [Fact]
    public void AdditionOperator_WithSameCurrency_ShouldReturnCorrectSum()
    {
        // Arrange
        var money1 = new Money(50.25m, "USD");
        var money2 = new Money(75.75m, "USD");

        // Act
        var result = money1 + money2;

        // Assert
        result.Amount.Should().Be(126.00m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void SubtractionOperator_WithSameCurrency_ShouldReturnCorrectDifference()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(30.00m, "USD");

        // Act
        var result = money1 - money2;

        // Assert
        result.Amount.Should().Be(70.00m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void MultiplicationOperator_ShouldReturnCorrectProduct()
    {
        // Arrange
        var money = new Money(12.50m, "USD");
        var factor = 4;

        // Act
        var result = money * factor;

        // Assert
        result.Amount.Should().Be(50.00m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void DivisionOperator_ShouldReturnCorrectQuotient()
    {
        // Arrange
        var money = new Money(150.00m, "USD");
        var divisor = 6;

        // Act
        var result = money / divisor;

        // Assert
        result.Amount.Should().Be(25.00m);
        result.Currency.Should().Be("USD");
    }

    #endregion

    #region Comparison Tests

    [Fact]
    public void GreaterThan_WithSameCurrency_ShouldReturnCorrectComparison()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(50.00m, "USD");

        // Act & Assert
        (money1 > money2).Should().BeTrue();
        (money2 > money1).Should().BeFalse();
    }

    [Fact]
    public void GreaterThan_WithDifferentCurrencies_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(50.00m, "EUR");

        // Act
        var act = () => money1 > money2;

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot compare different currencies: USD and EUR*");
    }

    [Fact]
    public void LessThan_WithSameCurrency_ShouldReturnCorrectComparison()
    {
        // Arrange
        var money1 = new Money(25.00m, "USD");
        var money2 = new Money(50.00m, "USD");

        // Act & Assert
        (money1 < money2).Should().BeTrue();
        (money2 < money1).Should().BeFalse();
    }

    [Fact]
    public void GreaterThanOrEqual_WithSameCurrency_ShouldReturnCorrectComparison()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(100.00m, "USD");
        var money3 = new Money(50.00m, "USD");

        // Act & Assert
        (money1 >= money2).Should().BeTrue();
        (money1 >= money3).Should().BeTrue();
        (money3 >= money1).Should().BeFalse();
    }

    [Fact]
    public void LessThanOrEqual_WithSameCurrency_ShouldReturnCorrectComparison()
    {
        // Arrange
        var money1 = new Money(50.00m, "USD");
        var money2 = new Money(50.00m, "USD");
        var money3 = new Money(100.00m, "USD");

        // Act & Assert
        (money1 <= money2).Should().BeTrue();
        (money1 <= money3).Should().BeTrue();
        (money3 <= money1).Should().BeFalse();
    }

    #endregion

    #region Equality Tests

    [Fact]
    public void Equals_WithSameAmountAndCurrency_ShouldReturnTrue()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(100.00m, "USD");

        // Act & Assert
        money1.Should().Be(money2);
        (money1 == money2).Should().BeTrue();
        (money1 != money2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentAmounts_ShouldReturnFalse()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(200.00m, "USD");

        // Act & Assert
        money1.Should().NotBe(money2);
        (money1 == money2).Should().BeFalse();
        (money1 != money2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentCurrencies_ShouldReturnFalse()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(100.00m, "EUR");

        // Act & Assert
        money1.Should().NotBe(money2);
        (money1 == money2).Should().BeFalse();
        (money1 != money2).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_WithSameValues_ShouldReturnSameHash()
    {
        // Arrange
        var money1 = new Money(100.00m, "USD");
        var money2 = new Money(100.00m, "USD");

        // Act & Assert
        money1.GetHashCode().Should().Be(money2.GetHashCode());
    }

    #endregion

    #region Property Tests

    [Fact]
    public void IsZero_WithZeroAmount_ShouldReturnTrue()
    {
        // Arrange
        var money = new Money(0.00m, "USD");

        // Act & Assert
        money.IsZero.Should().BeTrue();
        money.IsPositive.Should().BeFalse();
        money.IsNegative.Should().BeFalse();
    }

    [Fact]
    public void IsPositive_WithPositiveAmount_ShouldReturnTrue()
    {
        // Arrange
        var money = new Money(100.00m, "USD");

        // Act & Assert
        money.IsPositive.Should().BeTrue();
        money.IsZero.Should().BeFalse();
        money.IsNegative.Should().BeFalse();
    }

    [Fact]
    public void IsNegative_ShouldAlwaysBeFalse_SinceNegativeAmountsNotAllowed()
    {
        // Arrange
        var money = new Money(0.00m, "USD");
        var positiveNoney = new Money(100.00m, "USD");

        // Act & Assert
        money.IsNegative.Should().BeFalse();
        positiveNoney.IsNegative.Should().BeFalse();
    }

    #endregion

    #region String Representation Tests

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var money = new Money(123.45m, "USD");

        // Act
        var result = money.ToString();

        // Assert
        result.Should().Be("123.45 USD");
    }

    [Fact]
    public void ToString_WithFormatProvider_ShouldReturnCurrencyFormattedString()
    {
        // Arrange
        var money = new Money(123.45m, "USD");

        // Act
        var result = money.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Assert
        result.Should().Contain("123.45");
    }

    #endregion
}