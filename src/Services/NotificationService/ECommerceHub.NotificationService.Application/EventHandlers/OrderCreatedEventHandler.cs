using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Events.Orders;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.NotificationService.Application.EventHandlers;

/// <summary>
/// Handles OrderCreatedEvent to send order confirmation notifications
/// </summary>
public class OrderCreatedEventHandler : EventHandlerBase<OrderCreatedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly ITemplateService _templateService;
    private readonly IUserPreferenceService _userPreferenceService;

    public OrderCreatedEventHandler(
        INotificationService notificationService,
        ITemplateService templateService,
        IUserPreferenceService userPreferenceService,
        ILogger<OrderCreatedEventHandler> logger) : base(logger)
    {
        _notificationService = notificationService;
        _templateService = templateService;
        _userPreferenceService = userPreferenceService;
    }

    protected override async Task HandleEventAsync(OrderCreatedEvent eventMessage, MessageContext context)
    {
        Logger.LogInformation("Processing OrderCreatedEvent for Order {OrderId}, Customer {CustomerEmail}", 
            eventMessage.OrderId, eventMessage.CustomerEmail);

        try
        {
            // Get user notification preferences
            var preferences = await _userPreferenceService.GetUserPreferencesAsync(
                eventMessage.CustomerId.ToString(), CancellationToken.None);

            // Prepare template data
            var templateData = new
            {
                OrderId = eventMessage.OrderId,
                CustomerName = eventMessage.CustomerName,
                CustomerEmail = eventMessage.CustomerEmail,
                TotalAmount = eventMessage.TotalAmount,
                OrderStatus = eventMessage.Status,
                Items = eventMessage.Items?.Select(item => new
                {
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice
                }).ToList(),
                ShippingAddress = eventMessage.ShippingAddress != null ? new
                {
                    Street = eventMessage.ShippingAddress.Street,
                    City = eventMessage.ShippingAddress.City,
                    State = eventMessage.ShippingAddress.State,
                    ZipCode = eventMessage.ShippingAddress.ZipCode,
                    Country = eventMessage.ShippingAddress.Country
                } : null,
                PaymentMethod = eventMessage.PaymentMethod != null ? new
                {
                    Type = eventMessage.PaymentMethod.Type,
                    Last4Digits = eventMessage.PaymentMethod.Last4Digits,
                    CardBrand = eventMessage.PaymentMethod.CardBrand
                } : null,
                OrderDate = eventMessage.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"),
                SupportEmail = "support@ecommercehub.com",
                SupportPhone = "1-800-ECOMMERCE"
            };

            // Send email notification if enabled
            if (preferences?.EmailEnabled == true && !string.IsNullOrEmpty(eventMessage.CustomerEmail))
            {
                await SendOrderConfirmationEmail(eventMessage, templateData, context.CorrelationId);
            }

            // Send SMS notification if enabled and phone number available
            if (preferences?.SmsEnabled == true && !string.IsNullOrEmpty(preferences.PhoneNumber))
            {
                await SendOrderConfirmationSms(eventMessage, templateData, preferences.PhoneNumber, context.CorrelationId);
            }

            // Send push notification if enabled
            if (preferences?.PushEnabled == true)
            {
                await SendOrderConfirmationPush(eventMessage, templateData, eventMessage.CustomerId.ToString(), context.CorrelationId);
            }

            // Always send in-app notification
            await SendOrderConfirmationInApp(eventMessage, templateData, eventMessage.CustomerId.ToString(), context.CorrelationId);

            Logger.LogInformation("Successfully processed OrderCreatedEvent for Order {OrderId}", 
                eventMessage.OrderId);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error processing OrderCreatedEvent for Order {OrderId}: {Error}", 
                eventMessage.OrderId, ex.Message);
            throw;
        }
    }

    private async Task SendOrderConfirmationEmail(OrderCreatedEvent eventMessage, object templateData, string? correlationId)
    {
        var emailRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.Email,
            Priority = NotificationPriority.High,
            Recipients = new List<string> { eventMessage.CustomerEmail },
            TemplateId = "order-confirmation-email",
            TemplateData = templateData,
            Subject = $"Order Confirmation - #{eventMessage.OrderId}",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["eventType"] = "OrderCreated"
            }
        };

        await _notificationService.SendNotificationAsync(emailRequest, CancellationToken.None);
        Logger.LogDebug("Sent order confirmation email for Order {OrderId}", eventMessage.OrderId);
    }

    private async Task SendOrderConfirmationSms(OrderCreatedEvent eventMessage, object templateData, string phoneNumber, string? correlationId)
    {
        var smsRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.SMS,
            Priority = NotificationPriority.High,
            Recipients = new List<string> { phoneNumber },
            TemplateId = "order-confirmation-sms",
            TemplateData = templateData,
            Subject = "Order Confirmation",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["eventType"] = "OrderCreated"
            }
        };

        await _notificationService.SendNotificationAsync(smsRequest, CancellationToken.None);
        Logger.LogDebug("Sent order confirmation SMS for Order {OrderId}", eventMessage.OrderId);
    }

    private async Task SendOrderConfirmationPush(OrderCreatedEvent eventMessage, object templateData, string userId, string? correlationId)
    {
        var pushRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.Push,
            Priority = NotificationPriority.High,
            Recipients = new List<string> { userId },
            TemplateId = "order-confirmation-push",
            TemplateData = templateData,
            Subject = "Order Confirmed!",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["eventType"] = "OrderCreated",
                ["action"] = "view_order",
                ["actionData"] = eventMessage.OrderId.ToString()
            }
        };

        await _notificationService.SendNotificationAsync(pushRequest, CancellationToken.None);
        Logger.LogDebug("Sent order confirmation push notification for Order {OrderId}", eventMessage.OrderId);
    }

    private async Task SendOrderConfirmationInApp(OrderCreatedEvent eventMessage, object templateData, string userId, string? correlationId)
    {
        var inAppRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.InApp,
            Priority = NotificationPriority.High,
            Recipients = new List<string> { userId },
            TemplateId = "order-confirmation-inapp",
            TemplateData = templateData,
            Subject = "Your order has been confirmed",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["eventType"] = "OrderCreated",
                ["category"] = "order_updates",
                ["action"] = "view_order",
                ["actionData"] = eventMessage.OrderId.ToString()
            }
        };

        await _notificationService.SendNotificationAsync(inAppRequest, CancellationToken.None);
        Logger.LogDebug("Sent order confirmation in-app notification for Order {OrderId}", eventMessage.OrderId);
    }

    protected override async Task ValidateMessageAsync(OrderCreatedEvent message, MessageContext context)
    {
        if (message.OrderId == Guid.Empty)
        {
            throw new ArgumentException("OrderId cannot be empty", nameof(message.OrderId));
        }

        if (message.CustomerId == Guid.Empty)
        {
            throw new ArgumentException("CustomerId cannot be empty", nameof(message.CustomerId));
        }

        if (string.IsNullOrWhiteSpace(message.CustomerEmail))
        {
            throw new ArgumentException("CustomerEmail is required", nameof(message.CustomerEmail));
        }

        if (string.IsNullOrWhiteSpace(message.CustomerName))
        {
            throw new ArgumentException("CustomerName is required", nameof(message.CustomerName));
        }

        if (message.TotalAmount < 0)
        {
            throw new ArgumentException("TotalAmount cannot be negative", nameof(message.TotalAmount));
        }

        await Task.CompletedTask;
    }
}