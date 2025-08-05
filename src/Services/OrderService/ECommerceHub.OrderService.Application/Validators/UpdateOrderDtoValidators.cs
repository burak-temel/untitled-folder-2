using FluentValidation;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Domain.Enums;

namespace ECommerceHub.OrderService.Application.Validators;

/// <summary>
/// Validator for UpdateOrderStatusDto
/// </summary>
public class UpdateOrderStatusDtoValidator : AbstractValidator<UpdateOrderStatusDto>
{
    public UpdateOrderStatusDtoValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum()
            .WithMessage("Invalid order status");

        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .WithMessage("Reason cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Reason));

        RuleFor(x => x.TrackingNumber)
            .NotEmpty()
            .WithMessage("Tracking number is required when shipping an order")
            .MaximumLength(100)
            .WithMessage("Tracking number cannot exceed 100 characters")
            .When(x => x.Status == OrderStatus.Shipped);

        RuleFor(x => x.ExpectedDeliveryDate)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("Expected delivery date must be in the future")
            .When(x => x.ExpectedDeliveryDate.HasValue);

        // Business rule: Status transition validation
        RuleFor(x => x.Status)
            .Must((dto, status) => ValidateStatusTransition(status))
            .WithMessage("Invalid status transition");
    }

    private static bool ValidateStatusTransition(OrderStatus newStatus)
    {
        // This could be enhanced to validate against current status
        // For now, just ensure it's a valid enum value
        return Enum.IsDefined(typeof(OrderStatus), newStatus);
    }
}

/// <summary>
/// Validator for CancelOrderDto
/// </summary>
public class CancelOrderDtoValidator : AbstractValidator<CancelOrderDto>
{
    public CancelOrderDtoValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Cancellation reason is required")
            .MaximumLength(500)
            .WithMessage("Cancellation reason cannot exceed 500 characters")
            .MinimumLength(10)
            .WithMessage("Cancellation reason must be at least 10 characters");

        RuleFor(x => x.ProcessRefund)
            .NotNull()
            .WithMessage("Process refund flag is required");
    }
}

/// <summary>
/// Validator for UpdatePaymentDto
/// </summary>
public class UpdatePaymentDtoValidator : AbstractValidator<UpdatePaymentDto>
{
    public UpdatePaymentDtoValidator()
    {
        RuleFor(x => x.PaymentStatus)
            .IsInEnum()
            .WithMessage("Invalid payment status");

        RuleFor(x => x.PaymentMethod)
            .MaximumLength(50)
            .WithMessage("Payment method cannot exceed 50 characters")
            .When(x => !string.IsNullOrEmpty(x.PaymentMethod));

        RuleFor(x => x.TransactionId)
            .NotEmpty()
            .WithMessage("Transaction ID is required for successful payments")
            .MaximumLength(100)
            .WithMessage("Transaction ID cannot exceed 100 characters")
            .When(x => x.PaymentStatus == PaymentStatus.Paid);

        RuleFor(x => x.TransactionId)
            .MaximumLength(100)
            .WithMessage("Transaction ID cannot exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.TransactionId));
    }
}