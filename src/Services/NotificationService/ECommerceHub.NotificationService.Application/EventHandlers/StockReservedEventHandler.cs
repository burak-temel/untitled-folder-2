using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Events.Stock;
using ECommerceHub.Shared.Infrastructure.Messaging;
using ECommerceHub.Shared.Infrastructure.Messaging.Handlers;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.NotificationService.Application.EventHandlers;

/// <summary>
/// Handles StockReservedEvent to send stock reservation confirmation notifications
/// </summary>
public class StockReservedEventHandler : EventHandlerBase<StockReservedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly ITemplateService _templateService;
    private readonly IUserPreferenceService _userPreferenceService;

    public StockReservedEventHandler(
        INotificationService notificationService,
        ITemplateService templateService,
        IUserPreferenceService userPreferenceService,
        ILogger<StockReservedEventHandler> logger) : base(logger)
    {
        _notificationService = notificationService;
        _templateService = templateService;
        _userPreferenceService = userPreferenceService;
    }

    protected override async Task HandleEventAsync(StockReservedEvent eventMessage, MessageContext context)
    {
        Logger.LogInformation("Processing StockReservedEvent for Order {OrderId}, Reservation {ReservationId}", 
            eventMessage.OrderId, eventMessage.ReservationId);

        try
        {
            // Get user notification preferences
            var preferences = await _userPreferenceService.GetUserPreferencesAsync(
                eventMessage.CustomerId.ToString(), CancellationToken.None);

            // Prepare template data
            var templateData = new
            {
                OrderId = eventMessage.OrderId,
                CustomerId = eventMessage.CustomerId,
                ReservationId = eventMessage.ReservationId,
                ReservedItems = eventMessage.ReservedItems?.Select(item => new
                {
                    ProductName = item.ProductName,
                    ProductSku = item.ProductSku,
                    ReservedQuantity = item.ReservedQuantity,
                    UnitPrice = item.UnitPrice,
                    WarehouseId = item.WarehouseId,
                    RemainingQuantity = item.RemainingQuantity
                }).ToList(),
                TotalReservedValue = eventMessage.TotalReservedValue,
                ReservationExpiresAt = eventMessage.ReservationExpiresAt.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                WarehouseIds = eventMessage.WarehouseIds,
                ReservationDate = eventMessage.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"),
                ExpirationTimeMinutes = (int)(eventMessage.ReservationExpiresAt - eventMessage.OccurredAt).TotalMinutes,
                SupportEmail = "inventory@ecommercehub.com",
                SupportPhone = "1-800-INVENTORY"
            };

            // Send email notification if enabled (for high-value reservations or special customers)
            if (preferences?.EmailEnabled == true && ShouldSendEmailForReservation(eventMessage))
            {
                await SendStockReservationEmail(eventMessage, templateData, context.CorrelationId);
            }

            // Send SMS notification if enabled and urgent
            if (preferences?.SmsEnabled == true && !string.IsNullOrEmpty(preferences.PhoneNumber) && IsUrgentReservation(eventMessage))
            {
                await SendStockReservationSms(eventMessage, templateData, preferences.PhoneNumber, context.CorrelationId);
            }

            // Send push notification if enabled
            if (preferences?.PushEnabled == true)
            {
                await SendStockReservationPush(eventMessage, templateData, eventMessage.CustomerId.ToString(), context.CorrelationId);
            }

            // Always send in-app notification for transparency
            await SendStockReservationInApp(eventMessage, templateData, eventMessage.CustomerId.ToString(), context.CorrelationId);

            Logger.LogInformation("Successfully processed StockReservedEvent for Order {OrderId}, Reservation {ReservationId}", 
                eventMessage.OrderId, eventMessage.ReservationId);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error processing StockReservedEvent for Order {OrderId}, Reservation {ReservationId}: {Error}", 
                eventMessage.OrderId, eventMessage.ReservationId, ex.Message);
            throw;
        }
    }

    private async Task SendStockReservationEmail(StockReservedEvent eventMessage, object templateData, string? correlationId)
    {
        // Note: This would typically get customer email from a user service
        // For now, we'll use a placeholder or skip if not available
        Logger.LogDebug("Stock reservation email notification would be sent for Order {OrderId} (customer service integration needed)", 
            eventMessage.OrderId);

        // Uncomment when customer service integration is available:
        /*
        var emailRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.Email,
            Priority = NotificationPriority.Medium,
            Recipients = new List<string> { customerEmail },
            TemplateId = "stock-reservation-email",
            TemplateData = templateData,
            Subject = $"Stock Reserved for Order #{eventMessage.OrderId}",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["reservationId"] = eventMessage.ReservationId,
                ["eventType"] = "StockReserved"
            }
        };

        await _notificationService.SendNotificationAsync(emailRequest, CancellationToken.None);
        */
        
        await Task.CompletedTask;
    }

    private async Task SendStockReservationSms(StockReservedEvent eventMessage, object templateData, string phoneNumber, string? correlationId)
    {
        var smsRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.SMS,
            Priority = NotificationPriority.High,
            Recipients = new List<string> { phoneNumber },
            TemplateId = "stock-reservation-sms",
            TemplateData = templateData,
            Subject = "Stock Reserved - Action Required",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["reservationId"] = eventMessage.ReservationId,
                ["eventType"] = "StockReserved"
            }
        };

        await _notificationService.SendNotificationAsync(smsRequest, CancellationToken.None);
        Logger.LogDebug("Sent stock reservation SMS for Order {OrderId}", eventMessage.OrderId);
    }

    private async Task SendStockReservationPush(StockReservedEvent eventMessage, object templateData, string userId, string? correlationId)
    {
        var pushRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.Push,
            Priority = NotificationPriority.Medium,
            Recipients = new List<string> { userId },
            TemplateId = "stock-reservation-push",
            TemplateData = templateData,
            Subject = "Items Reserved",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["reservationId"] = eventMessage.ReservationId,
                ["eventType"] = "StockReserved",
                ["action"] = "complete_checkout",
                ["actionData"] = eventMessage.OrderId.ToString(),
                ["expiresAt"] = eventMessage.ReservationExpiresAt.ToString("O")
            }
        };

        await _notificationService.SendNotificationAsync(pushRequest, CancellationToken.None);
        Logger.LogDebug("Sent stock reservation push notification for Order {OrderId}", eventMessage.OrderId);
    }

    private async Task SendStockReservationInApp(StockReservedEvent eventMessage, object templateData, string userId, string? correlationId)
    {
        var inAppRequest = new SendNotificationRequestDto
        {
            CorrelationId = correlationId,
            Channel = NotificationChannel.InApp,
            Priority = NotificationPriority.Medium,
            Recipients = new List<string> { userId },
            TemplateId = "stock-reservation-inapp",
            TemplateData = templateData,
            Subject = "Stock reserved for your order",
            Metadata = new Dictionary<string, object>
            {
                ["orderId"] = eventMessage.OrderId,
                ["customerId"] = eventMessage.CustomerId,
                ["reservationId"] = eventMessage.ReservationId,
                ["eventType"] = "StockReserved",
                ["category"] = "inventory_updates",
                ["action"] = "complete_checkout",
                ["actionData"] = eventMessage.OrderId.ToString(),
                ["expiresAt"] = eventMessage.ReservationExpiresAt.ToString("O")
            }
        };

        await _notificationService.SendNotificationAsync(inAppRequest, CancellationToken.None);
        Logger.LogDebug("Sent stock reservation in-app notification for Order {OrderId}", eventMessage.OrderId);
    }

    private bool ShouldSendEmailForReservation(StockReservedEvent eventMessage)
    {
        // Send email for high-value reservations or specific conditions
        return eventMessage.TotalReservedValue > 500m || 
               eventMessage.ReservedItems.Count > 5 ||
               eventMessage.ReservedItems.Any(item => item.RemainingQuantity <= 5);
    }

    private bool IsUrgentReservation(StockReservedEvent eventMessage)
    {
        // Consider urgent if reservation expires within 30 minutes or low stock items
        var expiresWithinMinutes = (eventMessage.ReservationExpiresAt - DateTime.UtcNow).TotalMinutes;
        return expiresWithinMinutes <= 30 || 
               eventMessage.ReservedItems.Any(item => item.RemainingQuantity <= 2);
    }

    protected override async Task ValidateMessageAsync(StockReservedEvent message, MessageContext context)
    {
        if (message.OrderId == Guid.Empty)
        {
            throw new ArgumentException("OrderId cannot be empty", nameof(message.OrderId));
        }

        if (message.CustomerId == Guid.Empty)
        {
            throw new ArgumentException("CustomerId cannot be empty", nameof(message.CustomerId));
        }

        if (message.ReservationId == Guid.Empty)
        {
            throw new ArgumentException("ReservationId cannot be empty", nameof(message.ReservationId));
        }

        if (message.ReservedItems == null || !message.ReservedItems.Any())
        {
            throw new ArgumentException("ReservedItems cannot be empty", nameof(message.ReservedItems));
        }

        if (message.ReservationExpiresAt <= message.OccurredAt)
        {
            throw new ArgumentException("ReservationExpiresAt must be in the future", nameof(message.ReservationExpiresAt));
        }

        await Task.CompletedTask;
    }
}