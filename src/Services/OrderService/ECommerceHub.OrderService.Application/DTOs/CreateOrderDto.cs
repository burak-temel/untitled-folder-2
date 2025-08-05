using System.ComponentModel.DataAnnotations;

namespace ECommerceHub.OrderService.Application.DTOs;

/// <summary>
/// DTO for creating a new order
/// </summary>
public class CreateOrderDto
{
    /// <summary>
    /// Customer identifier who is placing the order
    /// </summary>
    [Required]
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Customer information
    /// </summary>
    [Required]
    public CustomerInfoDto CustomerInfo { get; set; } = null!;

    /// <summary>
    /// Shipping address for the order
    /// </summary>
    [Required]
    public AddressDto ShippingAddress { get; set; } = null!;

    /// <summary>
    /// Billing address for the order (optional, defaults to shipping address)
    /// </summary>
    public AddressDto? BillingAddress { get; set; }

    /// <summary>
    /// Order items to be included in the order
    /// </summary>
    [Required]
    [MinLength(1, ErrorMessage = "At least one order item is required")]
    public List<CreateOrderItemDto> OrderItems { get; set; } = new();

    /// <summary>
    /// Optional notes or special instructions for the order
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Preferred payment method
    /// </summary>
    [MaxLength(50)]
    public string? PaymentMethod { get; set; }
}

/// <summary>
/// DTO for creating an order item
/// </summary>
public class CreateOrderItemDto
{
    /// <summary>
    /// Product identifier
    /// </summary>
    [Required]
    public Guid ProductId { get; set; }

    /// <summary>
    /// Product name
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Product SKU (Stock Keeping Unit)
    /// </summary>
    [MaxLength(100)]
    public string? ProductSku { get; set; }

    /// <summary>
    /// Unit price of the product
    /// </summary>
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Unit price must be greater than 0")]
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Currency code (e.g., USD, EUR)
    /// </summary>
    [Required]
    [MaxLength(3)]
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// Quantity to order
    /// </summary>
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
    public int Quantity { get; set; }
}

/// <summary>
/// DTO for customer information
/// </summary>
public class CustomerInfoDto
{
    /// <summary>
    /// Customer's first name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Customer's last name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Customer's email address
    /// </summary>
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Customer's phone number
    /// </summary>
    [Phone]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }
}

/// <summary>
/// DTO for address information
/// </summary>
public class AddressDto
{
    /// <summary>
    /// Street address line 1
    /// </summary>
    [Required]
    [MaxLength(255)]
    public string Street { get; set; } = string.Empty;

    /// <summary>
    /// Street address line 2 (optional)
    /// </summary>
    [MaxLength(255)]
    public string? Street2 { get; set; }

    /// <summary>
    /// City name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// State or province
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string State { get; set; } = string.Empty;

    /// <summary>
    /// Postal/ZIP code
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string PostalCode { get; set; } = string.Empty;

    /// <summary>
    /// Country name or code
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Country { get; set; } = string.Empty;
}