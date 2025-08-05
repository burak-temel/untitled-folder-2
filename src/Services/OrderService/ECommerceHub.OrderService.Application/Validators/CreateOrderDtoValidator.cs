using FluentValidation;
using ECommerceHub.OrderService.Application.DTOs;

namespace ECommerceHub.OrderService.Application.Validators;

/// <summary>
/// Validator for CreateOrderDto
/// </summary>
public class CreateOrderDtoValidator : AbstractValidator<CreateOrderDto>
{
    public CreateOrderDtoValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("Customer ID is required");

        RuleFor(x => x.CustomerInfo)
            .NotNull()
            .WithMessage("Customer information is required")
            .SetValidator(new CustomerInfoDtoValidator());

        RuleFor(x => x.ShippingAddress)
            .NotNull()
            .WithMessage("Shipping address is required")
            .SetValidator(new AddressDtoValidator());

        RuleFor(x => x.BillingAddress)
            .SetValidator(new AddressDtoValidator())
            .When(x => x.BillingAddress != null);

        RuleFor(x => x.OrderItems)
            .NotNull()
            .WithMessage("Order items are required")
            .NotEmpty()
            .WithMessage("At least one order item is required")
            .Must(items => items.Count <= 50)
            .WithMessage("Cannot exceed 50 items per order");

        RuleForEach(x => x.OrderItems)
            .SetValidator(new CreateOrderItemDtoValidator());

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .WithMessage("Notes cannot exceed 1000 characters");

        RuleFor(x => x.PaymentMethod)
            .MaximumLength(50)
            .WithMessage("Payment method cannot exceed 50 characters");

        // Business rule: Minimum order amount
        RuleFor(x => x.OrderItems)
            .Must(ValidateMinimumOrderAmount)
            .WithMessage("Order total must be at least $5.00")
            .When(x => x.OrderItems != null && x.OrderItems.Any());
    }

    private static bool ValidateMinimumOrderAmount(List<CreateOrderItemDto> orderItems)
    {
        if (orderItems == null || !orderItems.Any())
            return false;

        var total = orderItems.Sum(item => item.UnitPrice * item.Quantity);
        return total >= 5.00m; // Minimum order amount
    }
}

/// <summary>
/// Validator for CreateOrderItemDto
/// </summary>
public class CreateOrderItemDtoValidator : AbstractValidator<CreateOrderItemDto>
{
    public CreateOrderItemDtoValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty()
            .WithMessage("Product ID is required");

        RuleFor(x => x.ProductName)
            .NotEmpty()
            .WithMessage("Product name is required")
            .MaximumLength(200)
            .WithMessage("Product name cannot exceed 200 characters");

        RuleFor(x => x.ProductSku)
            .MaximumLength(100)
            .WithMessage("Product SKU cannot exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.ProductSku));

        RuleFor(x => x.UnitPrice)
            .GreaterThan(0)
            .WithMessage("Unit price must be greater than 0")
            .LessThanOrEqualTo(10000)
            .WithMessage("Unit price cannot exceed $10,000");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .WithMessage("Currency is required")
            .Length(3)
            .WithMessage("Currency must be a 3-letter code")
            .Must(BeValidCurrency)
            .WithMessage("Invalid currency code");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Quantity must be at least 1")
            .LessThanOrEqualTo(100)
            .WithMessage("Cannot order more than 100 units of a single item");
    }

    private static bool BeValidCurrency(string currency)
    {
        var validCurrencies = new[] { "USD", "EUR", "GBP", "CAD", "AUD", "JPY", "TRY" };
        return validCurrencies.Contains(currency.ToUpperInvariant());
    }
}

/// <summary>
/// Validator for CustomerInfoDto
/// </summary>
public class CustomerInfoDtoValidator : AbstractValidator<CustomerInfoDto>
{
    public CustomerInfoDtoValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .WithMessage("First name is required")
            .MaximumLength(100)
            .WithMessage("First name cannot exceed 100 characters")
            .Matches(@"^[\p{L}\p{M}\s\-'\.]+$")
            .WithMessage("First name contains invalid characters");

        RuleFor(x => x.LastName)
            .NotEmpty()
            .WithMessage("Last name is required")
            .MaximumLength(100)
            .WithMessage("Last name cannot exceed 100 characters")
            .Matches(@"^[\p{L}\p{M}\s\-'\.]+$")
            .WithMessage("Last name contains invalid characters");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required")
            .EmailAddress()
            .WithMessage("Invalid email format")
            .MaximumLength(255)
            .WithMessage("Email cannot exceed 255 characters");

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\+?[\d\s\-\(\)]{10,20}$")
            .WithMessage("Invalid phone number format")
            .When(x => !string.IsNullOrEmpty(x.PhoneNumber));
    }
}

/// <summary>
/// Validator for AddressDto
/// </summary>
public class AddressDtoValidator : AbstractValidator<AddressDto>
{
    public AddressDtoValidator()
    {
        RuleFor(x => x.Street)
            .NotEmpty()
            .WithMessage("Street address is required")
            .MaximumLength(255)
            .WithMessage("Street address cannot exceed 255 characters");

        RuleFor(x => x.Street2)
            .MaximumLength(255)
            .WithMessage("Street address line 2 cannot exceed 255 characters")
            .When(x => !string.IsNullOrEmpty(x.Street2));

        RuleFor(x => x.City)
            .NotEmpty()
            .WithMessage("City is required")
            .MaximumLength(100)
            .WithMessage("City cannot exceed 100 characters")
            .Matches(@"^[\p{L}\p{M}\s\-'\.]+$")
            .WithMessage("City name contains invalid characters");

        RuleFor(x => x.State)
            .NotEmpty()
            .WithMessage("State is required")
            .MaximumLength(100)
            .WithMessage("State cannot exceed 100 characters");

        RuleFor(x => x.PostalCode)
            .NotEmpty()
            .WithMessage("Postal code is required")
            .MaximumLength(20)
            .WithMessage("Postal code cannot exceed 20 characters")
            .Matches(@"^[A-Za-z0-9\s\-]+$")
            .WithMessage("Invalid postal code format");

        RuleFor(x => x.Country)
            .NotEmpty()
            .WithMessage("Country is required")
            .MaximumLength(100)
            .WithMessage("Country cannot exceed 100 characters");
    }
}