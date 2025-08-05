using Bogus;
using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.Enums;
using ECommerceHub.OrderService.Domain.ValueObjects;
using ECommerceHub.Shared.Domain.ValueObjects;

namespace ECommerceHub.Tests.Shared.Factories;

/// <summary>
/// Test data factory for creating Order domain entities using Bogus
/// </summary>
public static class OrderTestDataFactory
{
    private static readonly Faker Faker = new();

    /// <summary>
    /// Creates a valid Order with default values
    /// </summary>
    public static Order CreateValidOrder(
        string? orderNumber = null,
        Guid? customerId = null,
        CustomerInfo? customerInfo = null,
        Address? shippingAddress = null,
        Address? billingAddress = null,
        string? notes = null)
    {
        var order = new Order(
            orderNumber ?? GenerateOrderNumber(),
            customerId ?? Guid.NewGuid(),
            customerInfo ?? CreateValidCustomerInfo(),
            shippingAddress ?? CreateValidAddress(),
            billingAddress,
            notes);

        return order;
    }

    /// <summary>
    /// Creates multiple valid orders
    /// </summary>
    public static List<Order> CreateValidOrders(int count)
    {
        return Enumerable.Range(0, count)
            .Select(_ => CreateValidOrder())
            .ToList();
    }

    /// <summary>
    /// Creates a valid OrderItem
    /// </summary>
    public static OrderItem CreateValidOrderItem(
        Guid? productId = null,
        string? productName = null,
        Money? unitPrice = null,
        int? quantity = null,
        string? productSku = null)
    {
        return new OrderItem(
            productId ?? Guid.NewGuid(),
            productName ?? Faker.Commerce.ProductName(),
            unitPrice ?? CreateValidMoney(),
            quantity ?? Faker.Random.Int(1, 10),
            productSku ?? Faker.Commerce.Ean13());
    }

    /// <summary>
    /// Creates a valid CustomerInfo value object
    /// </summary>
    public static CustomerInfo CreateValidCustomerInfo(
        string? firstName = null,
        string? lastName = null,
        string? email = null,
        string? phoneNumber = null)
    {
        return new CustomerInfo(
            firstName ?? Faker.Name.FirstName(),
            lastName ?? Faker.Name.LastName(),
            email ?? Faker.Internet.Email(),
            phoneNumber ?? Faker.Phone.PhoneNumber());
    }

    /// <summary>
    /// Creates a valid Address value object
    /// </summary>
    public static Address CreateValidAddress(
        string? street = null,
        string? city = null,
        string? state = null,
        string? postalCode = null,
        string? country = null,
        string? street2 = null)
    {
        return new Address(
            street ?? Faker.Address.StreetAddress(),
            city ?? Faker.Address.City(),
            state ?? Faker.Address.State(),
            postalCode ?? Faker.Address.ZipCode(),
            country ?? Faker.Address.Country(),
            street2);
    }

    /// <summary>
    /// Creates a valid Money value object
    /// </summary>
    public static Money CreateValidMoney(decimal? amount = null, string? currency = null)
    {
        return new Money(
            amount ?? Faker.Random.Decimal(1, 1000),
            currency ?? "USD");
    }

    /// <summary>
    /// Generates a unique order number
    /// </summary>
    public static string GenerateOrderNumber()
    {
        return $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Faker.Random.AlphaNumeric(6).ToUpper()}";
    }

    /// <summary>
    /// Creates an order builder for fluent test setup
    /// </summary>
    public static OrderBuilder Builder() => new();
}

/// <summary>
/// Builder pattern for creating test orders with fluent API
/// </summary>
public class OrderBuilder
{
    private string _orderNumber = OrderTestDataFactory.GenerateOrderNumber();
    private Guid _customerId = Guid.NewGuid();
    private CustomerInfo _customerInfo = OrderTestDataFactory.CreateValidCustomerInfo();
    private Address _shippingAddress = OrderTestDataFactory.CreateValidAddress();
    private Address? _billingAddress;
    private string? _notes;
    private readonly List<OrderItem> _items = new();
    private Money? _shippingAmount;
    private Money? _taxAmount;
    private Money? _discountAmount;

    public OrderBuilder WithOrderNumber(string orderNumber)
    {
        _orderNumber = orderNumber;
        return this;
    }

    public OrderBuilder WithCustomer(Guid customerId, CustomerInfo? customerInfo = null)
    {
        _customerId = customerId;
        if (customerInfo != null)
            _customerInfo = customerInfo;
        return this;
    }

    public OrderBuilder WithShippingAddress(Address address)
    {
        _shippingAddress = address;
        return this;
    }

    public OrderBuilder WithBillingAddress(Address address)
    {
        _billingAddress = address;
        return this;
    }

    public OrderBuilder WithNotes(string notes)
    {
        _notes = notes;
        return this;
    }

    public OrderBuilder WithItem(Guid productId, string productName, Money unitPrice, int quantity, string? productSku = null)
    {
        _items.Add(new OrderItem(productId, productName, unitPrice, quantity, productSku));
        return this;
    }

    public OrderBuilder WithRandomItems(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _items.Add(OrderTestDataFactory.CreateValidOrderItem());
        }
        return this;
    }

    public OrderBuilder WithShippingAmount(Money amount)
    {
        _shippingAmount = amount;
        return this;
    }

    public OrderBuilder WithTaxAmount(Money amount)
    {
        _taxAmount = amount;
        return this;
    }

    public OrderBuilder WithDiscountAmount(Money amount)
    {
        _discountAmount = amount;
        return this;
    }

    public Order Build()
    {
        var order = new Order(
            _orderNumber,
            _customerId,
            _customerInfo,
            _shippingAddress,
            _billingAddress,
            _notes);

        // Add items
        foreach (var item in _items)
        {
            order.AddItem(item.ProductId, item.ProductName, item.UnitPrice, item.Quantity, item.ProductSku);
        }

        // Set amounts
        if (_shippingAmount != null)
            order.SetShippingAmount(_shippingAmount);

        if (_taxAmount != null)
            order.SetTaxAmount(_taxAmount);

        if (_discountAmount != null)
            order.ApplyDiscount(_discountAmount);

        return order;
    }
}