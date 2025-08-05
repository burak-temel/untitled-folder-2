using ECommerceHub.Shared.Domain.Entities;
using ECommerceHub.Shared.Domain.ValueObjects;

namespace ECommerceHub.OrderService.Domain.Entities;

/// <summary>
/// Represents an item within an order
/// </summary>
public class OrderItem : BaseEntity
{
    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; private set; }

    /// <summary>
    /// Product name at the time of order
    /// </summary>
    public string ProductName { get; private set; }

    /// <summary>
    /// Product SKU (Stock Keeping Unit)
    /// </summary>
    public string? ProductSku { get; private set; }

    /// <summary>
    /// Unit price at the time of order
    /// </summary>
    public Money UnitPrice { get; private set; }

    /// <summary>
    /// Quantity ordered
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// Discount amount applied to this item
    /// </summary>
    public Money DiscountAmount { get; private set; }

    /// <summary>
    /// Total price for this item (UnitPrice * Quantity - DiscountAmount)
    /// </summary>
    public Money TotalPrice => (UnitPrice * Quantity) - DiscountAmount;

    /// <summary>
    /// Order that this item belongs to
    /// </summary>
    public Guid OrderId { get; private set; }

    // Private constructor for EF Core
    private OrderItem()
    {
        ProductName = string.Empty;
        UnitPrice = null!;
        DiscountAmount = null!;
    }

    /// <summary>
    /// Creates a new order item
    /// </summary>
    public OrderItem(Guid productId, string productName, Money unitPrice, int quantity, string? productSku = null)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product ID cannot be empty", nameof(productId));

        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("Product name cannot be empty", nameof(productName));

        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        ProductId = productId;
        ProductName = productName.Trim();
        ProductSku = productSku?.Trim();
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
        Quantity = quantity;
        DiscountAmount = Money.Zero(unitPrice.Currency);
    }

    /// <summary>
    /// Updates the quantity of this order item
    /// </summary>
    public void UpdateQuantity(int newQuantity)
    {
        if (newQuantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(newQuantity));

        Quantity = newQuantity;
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the unit price of this order item
    /// </summary>
    public void UpdateUnitPrice(Money newUnitPrice)
    {
        UnitPrice = newUnitPrice ?? throw new ArgumentNullException(nameof(newUnitPrice));
        UpdateTimestamp();
    }

    /// <summary>
    /// Applies a discount to this order item
    /// </summary>
    public void ApplyDiscount(Money discountAmount)
    {
        if (discountAmount == null)
            throw new ArgumentNullException(nameof(discountAmount));

        if (discountAmount.IsNegative)
            throw new ArgumentException("Discount amount cannot be negative", nameof(discountAmount));

        if (discountAmount.Currency != UnitPrice.Currency)
            throw new ArgumentException("Discount currency must match unit price currency", nameof(discountAmount));

        var maxDiscount = UnitPrice * Quantity;
        if (discountAmount > maxDiscount)
            throw new ArgumentException("Discount amount cannot exceed total item price", nameof(discountAmount));

        DiscountAmount = discountAmount;
        UpdateTimestamp();
    }
}