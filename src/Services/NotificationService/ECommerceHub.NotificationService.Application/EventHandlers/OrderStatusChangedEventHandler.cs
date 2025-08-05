using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Events.Orders;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.NotificationService.Application.EventHandlers;

/// <summary>
/// Handles OrderStatusChangedEvent to send order status update notifications
/// </summary>
public class OrderStatusChangedEventHandler : EventHandlerBase<OrderStatusChangedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly ITemplateService _templateService;
    private readonly IUserPreferenceService _userPreferenceService;

    // Status types that should trigger notifications
    private readonly HashSet<string> _notifiableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Confirmed", "Processing", "Shipped", "OutForDelivery", "Delivered", 
        "Cancelled", "Refunded", "Returned", "PartiallyShipped", "OnHold"
    };

    // High priority statuses
    private readonly HashSet<string> _highPriorityStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Shipped", "OutForDelivery", "Delivered", "Cancelled", "OnHold"
    };

    public OrderStatusChangedEventHandler(
        INotificationService notificationService,
        ITemplateService templateService,
        IUserPreferenceService userPreferenceService,
        ILogger<OrderStatusChangedEventHandler> logger) : base(logger)
    {
        _notificationService = notificationService;
        _templateService = templateService;
        _userPreferenceService = userPreferenceService;
    }

    protected override async Task HandleEventAsync(OrderStatusChangedEvent eventMessage, MessageContext context)
    {
        Logger.LogInformation("Processing OrderStatusChangedEvent for Order {OrderId}, Status: {PreviousStatus} -> {NewStatus}", 
            eventMessage.OrderId, eventMessage.PreviousStatus, eventMessage.NewStatus);

        try
        {
            // Skip notification if not required or status is not notifiable
            if (!eventMessage.RequiresNotification || !_notifiableStatuses.Contains(eventMessage.NewStatus))
            {
                Logger.LogDebug("Skipping notification for Order {OrderId}, Status {NewStatus} (not notifiable or not required)", 
                    eventMessage.OrderId, eventMessage.NewStatus);
                return;
            }

            // Get user notification preferences
            var preferences = await _userPreferenceService.GetUserPreferencesAsync(
                eventMessage.CustomerId.ToString(), CancellationToken.None);

            // Determine notification priority
            var priority = GetNotificationPriority(eventMessage);

            // Prepare template data
            var templateData = new
            {
                OrderId = eventMessage.OrderId,
                CustomerName = eventMessage.CustomerName,
                CustomerEmail = eventMessage.CustomerEmail,
                PreviousStatus = FormatStatusForDisplay(eventMessage.PreviousStatus),
                NewStatus = FormatStatusForDisplay(eventMessage.NewStatus),
                StatusReason = eventMessage.Reason,
                TotalAmount = eventMessage.TotalAmount,
                TrackingNumber = eventMessage.TrackingNumber,
                EstimatedDeliveryDate = eventMessage.EstimatedDeliveryDate?.ToString("yyyy-MM-dd"),
                Items = eventMessage.Items?.Select(item => new
                {
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice
                }).ToList(),
                StatusChangeDate = eventMessage.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"),
                StatusData = eventMessage.StatusData,
                SupportEmail = "support@ecommercehub.com",
                SupportPhone = "1-800-ECOMMERCE",
                IsShipped = eventMessage.NewStatus.Equals("Shipped", StringComparison.OrdinalIgnoreCase),
                IsDelivered = eventMessage.NewStatus.Equals("Delivered", StringComparison.OrdinalIgnoreCase),
                IsCancelled = eventMessage.NewStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase),
                TrackingUrl = !string.IsNullOrEmpty(eventMessage.TrackingNumber) 
                    ? $"https://ecommercehub.com/track/{eventMessage.TrackingNumber}" 
                    : null
            };

            // Send email notification if enabled
            if (preferences?.EmailEnabled == true && !string.IsNullOrEmpty(eventMessage.CustomerEmail))
            {
                await SendStatusChangeEmail(eventMessage, templateData, priority, context.CorrelationId);
            }

            // Send SMS notification if enabled and for high priority status changes
            if (preferences?.SmsEnabled == true && !string.IsNullOrEmpty(preferences.PhoneNumber) && 
                _highPriorityStatuses.Contains(eventMessage.NewStatus))
            {
                await SendStatusChangeSms(eventMessage, templateData, preferences.PhoneNumber, priority, context.CorrelationId);
            }

            // Send push notification if enabled
            if (preferences?.PushEnabled == true)
            {
                await SendStatusChangePush(eventMessage, templateData, eventMessage.CustomerId.ToString(), priority, context.CorrelationId);
            }

            // Always send in-app notification for order status updates
            await SendStatusChangeInApp(eventMessage, templateData, eventMessage.CustomerId.ToString(), priority, context.CorrelationId);

            Logger.LogInformation("Successfully processed OrderStatusChangedEvent for Order {OrderId}, Status: {NewStatus}", 
                eventMessage.OrderId, eventMessage.NewStatus);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error processing OrderStatusChangedEvent for Order {OrderId}, Status: {NewStatus}: {Error}", 
                eventMessage.OrderId, eventMessage.NewStatus, ex.Message);
            throw;
        }
    }

    private async Task SendStatusChangeEmail(OrderStatusChangedEvent eventMessage, object templateData, NotificationPriority priority, string? correlationId)
    {
        var templateId = GetEmailTemplateId(eventMessage.NewStatus);
        var subject = GetEmailSubject(eventMessage.NewStatus, eventMessage.OrderId);

        var emailRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.Email,
            Priority = priority,
            Recipients = new List<string> { eventMessage.CustomerEmail },
            TemplateId = templateId,
            TemplateData = templateData,
            Subject = subject,
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["previousStatus"] = eventMessage.PreviousStatus,
                ["newStatus"] = eventMessage.NewStatus,
                ["eventType"] = "OrderStatusChanged"
            }
        };

        await _notificationService.SendNotificationAsync(emailRequest, CancellationToken.None);
        Logger.LogDebug("Sent order status change email for Order {OrderId}, Status: {NewStatus}", 
            eventMessage.OrderId, eventMessage.NewStatus);
    }

    private async Task SendStatusChangeSms(OrderStatusChangedEvent eventMessage, object templateData, string phoneNumber, NotificationPriority priority, string? correlationId)
    {
        var smsRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.SMS,
            Priority = priority,
            Recipients = new List<string> { phoneNumber },
            TemplateId = "order-status-sms",
            TemplateData = templateData,
            Subject = GetSmsSubject(eventMessage.NewStatus),
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["previousStatus"] = eventMessage.PreviousStatus,
                ["newStatus"] = eventMessage.NewStatus,
                ["eventType"] = "OrderStatusChanged"
            }
        };

        await _notificationService.SendNotificationAsync(smsRequest, CancellationToken.None);
        Logger.LogDebug("Sent order status change SMS for Order {OrderId}, Status: {NewStatus}", 
            eventMessage.OrderId, eventMessage.NewStatus);
    }

    private async Task SendStatusChangePush(OrderStatusChangedEvent eventMessage, object templateData, string userId, NotificationPriority priority, string? correlationId)
    {
        var pushRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.Push,
            Priority = priority,
            Recipients = new List<string> { userId },
            TemplateId = "order-status-push",
            TemplateData = templateData,
            Subject = GetPushSubject(eventMessage.NewStatus),
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["previousStatus"] = eventMessage.PreviousStatus,
                ["newStatus"] = eventMessage.NewStatus,
                ["eventType"] = "OrderStatusChanged",
                ["action"] = GetPushAction(eventMessage.NewStatus),
                ["actionData"] = eventMessage.OrderId.ToString()
            }
        };

        await _notificationService.SendNotificationAsync(pushRequest, CancellationToken.None);
        Logger.LogDebug("Sent order status change push notification for Order {OrderId}, Status: {NewStatus}", 
            eventMessage.OrderId, eventMessage.NewStatus);
    }

    private async Task SendStatusChangeInApp(OrderStatusChangedEvent eventMessage, object templateData, string userId, NotificationPriority priority, string? correlationId)
    {
        var inAppRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.InApp,
            Priority = priority,
            Recipients = new List<string> { userId },
            TemplateId = "order-status-inapp",
            TemplateData = templateData,
            Subject = GetInAppSubject(eventMessage.NewStatus, eventMessage.OrderId),
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["previousStatus"] = eventMessage.PreviousStatus,
                ["newStatus"] = eventMessage.NewStatus,
                ["eventType"] = "OrderStatusChanged",
                ["category"] = "order_updates",
                ["action"] = GetInAppAction(eventMessage.NewStatus),
                ["actionData"] = eventMessage.OrderId.ToString()
            }
        };

        await _notificationService.SendNotificationAsync(inAppRequest, CancellationToken.None);
        Logger.LogDebug("Sent order status change in-app notification for Order {OrderId}, Status: {NewStatus}", 
            eventMessage.OrderId, eventMessage.NewStatus);
    }

    private NotificationPriority GetNotificationPriority(OrderStatusChangedEvent eventMessage)
    {
        return eventMessage.NotificationPriority.ToLowerInvariant() switch
        {
            "high" => NotificationPriority.High,
            "low" => NotificationPriority.Low,
            _ => _highPriorityStatuses.Contains(eventMessage.NewStatus) ? NotificationPriority.High : NotificationPriority.Medium
        };
    }

    private string GetEmailTemplateId(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "shipped" => "order-shipped-email",
            "delivered" => "order-delivered-email",
            "cancelled" => "order-cancelled-email",
            "refunded" => "order-refunded-email",
            "onhold" => "order-onhold-email",
            _ => "order-status-email"
        };
    }

    private string GetEmailSubject(string status, Guid orderId)
    {
        return status.ToLowerInvariant() switch
        {
            "shipped" => $"Your order #{orderId} has been shipped!",
            "delivered" => $"Your order #{orderId} has been delivered",
            "cancelled" => $"Your order #{orderId} has been cancelled",
            "refunded" => $"Your order #{orderId} has been refunded",
            "onhold" => $"Your order #{orderId} is on hold",
            _ => $"Order Status Update - #{orderId}"
        };
    }

    private string GetSmsSubject(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "shipped" => "Order Shipped",
            "delivered" => "Order Delivered",
            "cancelled" => "Order Cancelled",
            "onhold" => "Order On Hold",
            _ => "Order Update"
        };
    }

    private string GetPushSubject(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "shipped" => "📦 Your order is on its way!",
            "delivered" => "✅ Your order has been delivered",
            "cancelled" => "❌ Your order has been cancelled",
            "onhold" => "⏸️ Your order is on hold",
            _ => "📋 Order status updated"
        };
    }

    private string GetInAppSubject(string status, Guid orderId)
    {
        return status.ToLowerInvariant() switch
        {
            "shipped" => $"Order #{orderId} is on its way",
            "delivered" => $"Order #{orderId} has been delivered",
            "cancelled" => $"Order #{orderId} has been cancelled",
            "onhold" => $"Order #{orderId} is on hold",
            _ => $"Order #{orderId} status updated"
        };
    }

    private string GetPushAction(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "shipped" => "track_order",
            "delivered" => "view_order",
            "cancelled" => "view_order",
            _ => "view_order"
        };
    }

    private string GetInAppAction(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "shipped" => "track_order",
            "delivered" => "rate_order",
            "cancelled" => "view_refund",
            _ => "view_order"
        };
    }

    private string FormatStatusForDisplay(string status)
    {
        // Convert camelCase/PascalCase to human-readable format
        return System.Text.RegularExpressions.Regex.Replace(status, "(\\B[A-Z])", " $1");
    }

    protected override async Task ValidateMessageAsync(OrderStatusChangedEvent message, MessageContext context)
    {
        if (message.OrderId == Guid.Empty)
        {
            throw new ArgumentException("OrderId cannot be empty", nameof(message.OrderId));
        }

        if (message.CustomerId == Guid.Empty)
        {
            throw new ArgumentException("CustomerId cannot be empty", nameof(message.CustomerId));
        }

        if (string.IsNullOrWhiteSpace(message.NewStatus))
        {
            throw new ArgumentException("NewStatus is required", nameof(message.NewStatus));
        }

        if (string.IsNullOrWhiteSpace(message.PreviousStatus))
        {
            throw new ArgumentException("PreviousStatus is required", nameof(message.PreviousStatus));
        }

        if (message.NewStatus.Equals(message.PreviousStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("NewStatus cannot be the same as PreviousStatus");
        }

        await Task.CompletedTask;
    }
}