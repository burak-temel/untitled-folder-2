using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using ECommerceHub.Shared.Domain.Events.Notifications;
using ECommerceHub.Shared.Infrastructure.Messaging.Publishers;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ECommerceHub.NotificationService.Infrastructure.Services;

/// <summary>
/// Implementation of notification service for sending notifications via multiple channels
/// </summary>
public class NotificationService : INotificationService
{
    private readonly IEmailProvider _emailProvider;
    private readonly ISmsProvider _smsProvider;
    private readonly IPushProvider _pushProvider;
    private readonly ITemplateEngine _templateEngine;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IEmailProvider emailProvider,
        ISmsProvider smsProvider,
        IPushProvider pushProvider,
        ITemplateEngine templateEngine,
        IEventPublisher eventPublisher,
        ILogger<NotificationService> logger)
    {
        _emailProvider = emailProvider;
        _smsProvider = smsProvider;
        _pushProvider = pushProvider;
        _templateEngine = templateEngine;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<NotificationResponseDto> SendNotificationAsync(SendNotificationRequestDto request, CancellationToken cancellationToken = default)
    {
        var notificationId = Guid.NewGuid();
        var stopwatch = Stopwatch.StartNew();
        
        _logger.LogInformation("Sending {Channel} notification {NotificationId} to {RecipientCount} recipients using template {TemplateId}",
            request.Channel, notificationId, request.Recipients.Count, request.TemplateId);

        try
        {
            // Render template if template data is provided
            string finalSubject = request.Subject;
            string finalBody = request.Body ?? string.Empty;

            if (request.TemplateData != null && !string.IsNullOrEmpty(request.TemplateId))
            {
                var templateResult = await RenderTemplateAsync(request.TemplateId, request.Subject, request.Body, request.TemplateData);
                finalSubject = templateResult.Subject;
                finalBody = templateResult.Body;
            }

            // Send via appropriate channel
            var success = await SendViaChannelAsync(request.Channel, request.Recipients, finalSubject, finalBody, request.Metadata);

            stopwatch.Stop();
            var status = success ? NotificationStatus.Sent : NotificationStatus.Failed;
            var message = success ? "Notification sent successfully" : "Failed to send notification";

            _logger.LogInformation("Notification {NotificationId} {Status}: {Message}", 
                notificationId, status, message);

            // Publish monitoring event if notification was successfully sent
            if (success)
            {
                await PublishNotificationSentEventAsync(notificationId, request, finalSubject, stopwatch.ElapsedMilliseconds, cancellationToken);
            }

            return new NotificationResponseDto
            {
                NotificationId = notificationId,
                Status = status,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                ScheduledAt = request.ScheduledAt
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error sending notification {NotificationId}: {Error}", 
                notificationId, ex.Message);

            return new NotificationResponseDto
            {
                NotificationId = notificationId,
                Status = NotificationStatus.Failed,
                Message = $"Error sending notification: {ex.Message}",
                CreatedAt = DateTime.UtcNow,
                ScheduledAt = request.ScheduledAt
            };
        }
    }

    public async Task<NotificationResponseDto> ScheduleNotificationAsync(ScheduleNotificationRequestDto request, CancellationToken cancellationToken = default)
    {
        // For demo purposes, just simulate scheduling
        _logger.LogInformation("Scheduling notification for {ScheduledAt} using template {TemplateId}", 
            request.ScheduledAt, request.TemplateId);

        return new NotificationResponseDto
        {
            NotificationId = Guid.NewGuid(),
            Status = NotificationStatus.Scheduled,
            Message = "Notification scheduled successfully",
            CreatedAt = DateTime.UtcNow,
            ScheduledAt = request.ScheduledAt
        };
    }

    public async Task<BulkNotificationResponseDto> SendBulkNotificationsAsync(BulkNotificationRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Sending bulk notifications: {Count} notifications using template {TemplateId}", 
            request.Notifications.Count, request.TemplateId);

        var responses = new List<NotificationResponseDto>();
        int successCount = 0;
        int failureCount = 0;
        var errors = new List<string>();

        foreach (var notification in request.Notifications)
        {
            try
            {
                var sendRequest = new SendNotificationRequestDto
                {
                    Channel = NotificationChannel.Email, // Default to email for bulk
                    Priority = request.Priority,
                    Recipients = new List<string> { notification.RecipientId },
                    TemplateId = request.TemplateId.ToString(),
                    TemplateData = notification.Parameters,
                    Subject = "Bulk Notification",
                    Metadata = notification.Metadata?.ToDictionary(kvp => kvp.Key, kvp => (object)kvp.Value)
                };

                var response = await SendNotificationAsync(sendRequest, cancellationToken);
                responses.Add(response);

                if (response.Status == NotificationStatus.Sent)
                    successCount++;
                else
                    failureCount++;
            }
            catch (Exception ex)
            {
                failureCount++;
                errors.Add($"Failed to send to {notification.RecipientId}: {ex.Message}");
                _logger.LogError(ex, "Error sending bulk notification to {RecipientId}", notification.RecipientId);
            }
        }

        return new BulkNotificationResponseDto
        {
            Notifications = responses,
            TotalCount = request.Notifications.Count,
            SuccessCount = successCount,
            FailureCount = failureCount,
            Errors = errors
        };
    }

    public async Task<NotificationStatusDto?> GetNotificationStatusAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        // For demo purposes, return a mock status
        _logger.LogInformation("Getting status for notification {NotificationId}", notificationId);

        return new NotificationStatusDto
        {
            Id = notificationId,
            Status = NotificationStatus.Sent,
            CreatedAt = DateTime.UtcNow.AddMinutes(-5),
            SentAt = DateTime.UtcNow.AddMinutes(-4),
            Provider = "Demo Provider"
        };
    }

    public async Task<List<NotificationHistoryDto>> GetNotificationHistoryAsync(string userId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting notification history for user {UserId}, page {Page}, pageSize {PageSize}", 
            userId, page, pageSize);

        // Return empty list for demo
        return new List<NotificationHistoryDto>();
    }

    public async Task<bool> CancelNotificationAsync(Guid notificationId, string? reason = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Cancelling notification {NotificationId}, reason: {Reason}", 
            notificationId, reason);

        // For demo purposes, always return true
        return true;
    }

    public async Task<NotificationResponseDto> RetryNotificationAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrying notification {NotificationId}", notificationId);

        return new NotificationResponseDto
        {
            NotificationId = Guid.NewGuid(),
            Status = NotificationStatus.Sent,
            Message = "Notification retried successfully",
            CreatedAt = DateTime.UtcNow
        };
    }

    public async Task<NotificationStatisticsDto> GetNotificationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting notification statistics from {FromDate} to {ToDate}", fromDate, toDate);

        return new NotificationStatisticsDto
        {
            TotalNotifications = 100,
            SentNotifications = 95,
            FailedNotifications = 5,
            SuccessRate = 95.0
        };
    }

    public async Task<List<DeliveryAnalyticsDto>> GetDeliveryAnalyticsAsync(NotificationChannel? channel = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting delivery analytics for channel {Channel} from {FromDate} to {ToDate}", 
            channel, fromDate, toDate);

        return new List<DeliveryAnalyticsDto>();
    }

    private async Task<(string Subject, string Body)> RenderTemplateAsync(string templateId, string subject, string? body, object templateData)
    {
        try
        {
            var parameters = templateData as Dictionary<string, object> ?? 
                             new Dictionary<string, object> { { "data", templateData } };

            var subjectResult = await _templateEngine.ProcessAsync(subject, parameters);
            var renderedSubject = subjectResult.IsSuccess ? subjectResult.ProcessedContent ?? subject : subject;

            string renderedBody;
            if (!string.IsNullOrEmpty(body))
            {
                var bodyResult = await _templateEngine.ProcessAsync(body, parameters);
                renderedBody = bodyResult.IsSuccess ? bodyResult.ProcessedContent ?? body : body;
            }
            else
            {
                renderedBody = GetDefaultTemplateBody(templateId, templateData);
            }

            return (renderedSubject, renderedBody);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rendering template {TemplateId}: {Error}", templateId, ex.Message);
            return (subject, body ?? string.Empty);
        }
    }

    private async Task<bool> SendViaChannelAsync(NotificationChannel channel, List<string> recipients, string subject, string body, Dictionary<string, object>? metadata)
    {
        try
        {
            switch (channel)
            {
                case NotificationChannel.Email:
                    return await SendEmailAsync(recipients, subject, body, metadata);
                    
                case NotificationChannel.SMS:
                    return await SendSmsAsync(recipients, body, metadata);
                    
                case NotificationChannel.Push:
                    return await SendPushAsync(recipients, subject, body, metadata);
                    
                case NotificationChannel.InApp:
                    return await SendInAppAsync(recipients, subject, body, metadata);
                    
                default:
                    _logger.LogWarning("Unsupported notification channel: {Channel}", channel);
                    return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending via {Channel}: {Error}", channel, ex.Message);
            return false;
        }
    }

    private async Task<bool> SendEmailAsync(List<string> recipients, string subject, string body, Dictionary<string, object>? metadata)
    {
        try
        {
            foreach (var recipient in recipients)
            {
                var emailMessage = new EmailMessage
                {
                    RecipientAddress = recipient,
                    Subject = subject,
                    Body = body,
                    HtmlBody = body, // Assuming body can be HTML
                    Metadata = metadata
                };

                var result = await _emailProvider.SendEmailAsync(emailMessage);
                if (!result.IsSuccess)
                {
                    _logger.LogWarning("Failed to send email to {Recipient}: {Error}", recipient, result.ErrorMessage);
                    return false;
                }
                _logger.LogDebug("Email sent to {Recipient}", recipient);
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email: {Error}", ex.Message);
            return false;
        }
    }

    private async Task<bool> SendSmsAsync(List<string> recipients, string message, Dictionary<string, object>? metadata)
    {
        try
        {
            foreach (var recipient in recipients)
            {
                var smsMessage = new SmsMessage
                {
                    RecipientAddress = recipient,
                    Subject = string.Empty, // SMS doesn't have subject
                    Body = message,
                    Metadata = metadata
                };

                var result = await _smsProvider.SendSmsAsync(smsMessage);
                if (!result.IsSuccess)
                {
                    _logger.LogWarning("Failed to send SMS to {Recipient}: {Error}", recipient, result.ErrorMessage);
                    return false;
                }
                _logger.LogDebug("SMS sent to {Recipient}", recipient);
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending SMS: {Error}", ex.Message);
            return false;
        }
    }

    private async Task<bool> SendPushAsync(List<string> recipients, string title, string body, Dictionary<string, object>? metadata)
    {
        try
        {
            foreach (var recipient in recipients)
            {
                var pushMessage = new PushMessage
                {
                    RecipientAddress = recipient,
                    Subject = title,
                    Body = body,
                    Metadata = metadata,
                    Data = metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value?.ToString() ?? string.Empty) ?? new Dictionary<string, string>()
                };

                var result = await _pushProvider.SendPushNotificationAsync(pushMessage);
                if (!result.IsSuccess)
                {
                    _logger.LogWarning("Failed to send push notification to {Recipient}: {Error}", recipient, result.ErrorMessage);
                    return false;
                }
                _logger.LogDebug("Push notification sent to {Recipient}", recipient);
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending push notification: {Error}", ex.Message);
            return false;
        }
    }

    private async Task<bool> SendInAppAsync(List<string> recipients, string title, string body, Dictionary<string, object>? metadata)
    {
        try
        {
            // For demo purposes, just log the in-app notification
            foreach (var recipient in recipients)
            {
                _logger.LogInformation("In-app notification for {Recipient}: {Title} - {Body}", 
                    recipient, title, body);
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending in-app notification: {Error}", ex.Message);
            return false;
        }
    }

    private string GetDefaultTemplateBody(string templateId, object templateData)
    {
        // Return a simple default template based on template ID
        return templateId.ToLowerInvariant() switch
        {
            "order-confirmation-email" => "Thank you for your order! Your order has been confirmed and is being processed.",
            "order-confirmation-sms" => "Your order has been confirmed. Thank you for shopping with us!",
            "order-confirmation-push" => "Order confirmed! Check the app for details.",
            "order-confirmation-inapp" => "Your order has been successfully confirmed and is now being processed.",
            "stock-reservation-sms" => "Items reserved for your order. Complete checkout to secure your purchase.",
            "stock-reservation-push" => "Items in your cart are reserved. Complete your purchase now!",
            "stock-reservation-inapp" => "We've reserved the items in your cart. Complete your order to secure them.",
            "order-status-email" => "Your order status has been updated. Check your account for details.",
            "order-status-sms" => "Order status update. Check the app for details.",
            "order-status-push" => "Your order status has been updated!",
            "order-status-inapp" => "Your order status has been updated. Tap to view details.",
            _ => $"Notification from ECommerce Hub. Template: {templateId}"
        };
    }

    private async Task PublishNotificationSentEventAsync(
        Guid notificationId, 
        SendNotificationRequestDto request, 
        string finalSubject, 
        long deliveryTimeMs, 
        CancellationToken cancellationToken)
    {
        try
        {
            // Extract orderId and customerId from metadata if available
            Guid? orderId = null;
            Guid? customerId = null;
            string notificationType = "unknown";
            string provider = GetProviderName(request.Channel);

            if (request.Metadata != null)
            {
                if (request.Metadata.TryGetValue("orderId", out var orderIdObj) && Guid.TryParse(orderIdObj?.ToString(), out var parsedOrderId))
                {
                    orderId = parsedOrderId;
                }

                if (request.Metadata.TryGetValue("customerId", out var customerIdObj) && Guid.TryParse(customerIdObj?.ToString(), out var parsedCustomerId))
                {
                    customerId = parsedCustomerId;
                }

                if (request.Metadata.TryGetValue("eventType", out var eventTypeObj))
                {
                    notificationType = eventTypeObj?.ToString() ?? "unknown";
                }
            }

            var notificationSentEvent = new NotificationSentEvent
            {
                NotificationId = notificationId,
                OrderId = orderId,
                CustomerId = customerId,
                NotificationType = notificationType,
                Channel = request.Channel.ToString(),
                RecipientEmail = request.Channel == NotificationChannel.Email ? request.Recipients.FirstOrDefault() : null,
                RecipientPhone = request.Channel == NotificationChannel.SMS ? request.Recipients.FirstOrDefault() : null,
                TemplateId = request.TemplateId,
                Subject = finalSubject,
                Priority = request.Priority.ToString(),
                CorrelationId = request.CorrelationId,
                Provider = provider,
                DeliveryTimeMs = deliveryTimeMs,
                Metadata = request.Metadata ?? new Dictionary<string, object>(),
                ServiceName = "NotificationService"
            };

            await _eventPublisher.PublishEventAsync(notificationSentEvent, cancellationToken);
            
            _logger.LogDebug("Published NotificationSentEvent for notification {NotificationId} with orderId {OrderId}", 
                notificationId, orderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish NotificationSentEvent for notification {NotificationId}: {Error}", 
                notificationId, ex.Message);
            // Don't rethrow - we don't want monitoring failures to break notification sending
        }
    }

    private string GetProviderName(NotificationChannel channel)
    {
        return channel switch
        {
            NotificationChannel.Email => "EmailProvider",
            NotificationChannel.SMS => "SmsProvider", 
            NotificationChannel.Push => "PushProvider",
            NotificationChannel.InApp => "InAppProvider",
            _ => "UnknownProvider"
        };
    }
}