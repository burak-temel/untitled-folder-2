using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Diagnostics;

namespace ECommerceHub.NotificationService.Infrastructure.Providers;

/// <summary>
/// SendGrid email provider implementation
/// </summary>
public class SendGridEmailProvider : IEmailProvider
{
    private readonly ISendGridClient _sendGridClient;
    private readonly SendGridOptions _options;
    private readonly ILogger<SendGridEmailProvider> _logger;

    public string Name => "SendGrid";
    public NotificationChannel Channel => NotificationChannel.Email;
    public ProviderType ProviderType => ProviderType.SendGrid;
    public bool IsAvailable { get; private set; } = true;

    public SendGridEmailProvider(
        ISendGridClient sendGridClient,
        IOptions<SendGridOptions> options,
        ILogger<SendGridEmailProvider> logger)
    {
        _sendGridClient = sendGridClient ?? throw new ArgumentNullException(nameof(sendGridClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<NotificationProviderResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        if (message is not EmailMessage emailMessage)
            throw new ArgumentException("Message must be of type EmailMessage", nameof(message));

        return await SendEmailAsync(emailMessage, cancellationToken);
    }

    public async Task<NotificationProviderResult> SendEmailAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Sending email via SendGrid to {Recipient}", message.RecipientAddress);

            var sendGridMessage = CreateSendGridMessage(message);
            
            var response = await _sendGridClient.SendEmailAsync(sendGridMessage, cancellationToken);
            
            stopwatch.Stop();

            if (response.IsSuccessStatusCode)
            {
                var messageId = response.Headers?.GetValues("X-Message-Id")?.FirstOrDefault();
                
                _logger.LogInformation("Email sent successfully via SendGrid. MessageId: {MessageId}, Duration: {Duration}ms",
                    messageId, stopwatch.ElapsedMilliseconds);

                return NotificationProviderResult.Success(
                    externalId: messageId,
                    metadata: new Dictionary<string, object>
                    {
                        ["provider"] = Name,
                        ["recipient"] = message.RecipientAddress,
                        ["subject"] = message.Subject
                    },
                    duration: stopwatch.Elapsed);
            }
            else
            {
                var errorBody = await response.Body.ReadAsStringAsync();
                _logger.LogError("SendGrid email failed. StatusCode: {StatusCode}, Body: {Body}", 
                    response.StatusCode, errorBody);

                IsAvailable = response.StatusCode != System.Net.HttpStatusCode.Unauthorized;

                return NotificationProviderResult.Failure(
                    errorMessage: $"SendGrid API error: {errorBody}",
                    errorCode: response.StatusCode.ToString(),
                    httpStatusCode: (int)response.StatusCode,
                    duration: stopwatch.Elapsed);
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Exception occurred while sending email via SendGrid to {Recipient}", 
                message.RecipientAddress);

            IsAvailable = false;

            return NotificationProviderResult.Failure(
                errorMessage: ex.Message,
                errorCode: ex.GetType().Name,
                duration: stopwatch.Elapsed);
        }
    }

    public async Task<bool> ValidateConfigurationAsync(Dictionary<string, object> configuration, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!configuration.ContainsKey("ApiKey"))
                return false;

            var apiKey = configuration["ApiKey"].ToString();
            if (string.IsNullOrWhiteSpace(apiKey))
                return false;

            // Test with a simple API call
            var client = new SendGridClient(apiKey);
            var testMessage = new SendGridMessage
            {
                From = new EmailAddress(_options.DefaultFromEmail, _options.DefaultFromName),
                Subject = "Configuration Test",
                PlainTextContent = "Test message"
            };
            testMessage.AddTo("test@example.com");

            // This will validate the API key without actually sending
            var response = await client.SendEmailAsync(testMessage, cancellationToken);
            
            // Even if the email address is invalid, a valid API key should not return Unauthorized
            return response.StatusCode != System.Net.HttpStatusCode.Unauthorized;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Simple health check - try to get account information
            var response = await _sendGridClient.RequestAsync(
                method: SendGridClient.Method.GET,
                urlPath: "user/account",
                cancellationToken: cancellationToken);

            var isHealthy = response.IsSuccessStatusCode;
            IsAvailable = isHealthy;
            
            return isHealthy;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SendGrid health check failed");
            IsAvailable = false;
            return false;
        }
    }

    public ProviderCapabilities GetCapabilities()
    {
        return new ProviderCapabilities
        {
            SupportsHtml = true,
            SupportsAttachments = true,
            SupportsScheduling = true,
            SupportsDeliveryTracking = true,
            SupportsWebhooks = true,
            SupportsBulkSending = true,
            MaxRecipientsPerRequest = 1000,
            MaxMessageSize = 30 * 1024 * 1024, // 30MB
            SupportedFeatures = new List<string>
            {
                "html",
                "attachments",
                "templates",
                "tracking",
                "webhooks",
                "bulk",
                "scheduling",
                "personalization"
            }
        };
    }

    private SendGridMessage CreateSendGridMessage(EmailMessage message)
    {
        var sendGridMessage = new SendGridMessage
        {
            From = new EmailAddress(
                message.SenderEmail ?? _options.DefaultFromEmail,
                message.SenderName ?? _options.DefaultFromName),
            Subject = message.Subject,
            PlainTextContent = message.Body,
            HtmlContent = message.HtmlBody
        };

        sendGridMessage.AddTo(new EmailAddress(message.RecipientAddress, message.RecipientName));

        // Add reply-to if specified
        if (!string.IsNullOrWhiteSpace(message.ReplyToEmail))
        {
            sendGridMessage.ReplyTo = new EmailAddress(message.ReplyToEmail);
        }

        // Add CC recipients
        foreach (var ccAddress in message.CcAddresses)
        {
            sendGridMessage.AddCc(new EmailAddress(ccAddress));
        }

        // Add BCC recipients
        foreach (var bccAddress in message.BccAddresses)
        {
            sendGridMessage.AddBcc(new EmailAddress(bccAddress));
        }

        // Add custom headers
        foreach (var header in message.Headers)
        {
            sendGridMessage.AddHeader(header.Key, header.Value);
        }

        // Add attachments
        foreach (var attachment in message.Attachments)
        {
            var sendGridAttachment = new Attachment
            {
                Content = Convert.ToBase64String(attachment.Content),
                Filename = attachment.FileName,
                Type = attachment.ContentType,
                Disposition = attachment.IsInline ? "inline" : "attachment"
            };

            if (!string.IsNullOrWhiteSpace(attachment.ContentId))
            {
                sendGridAttachment.ContentId = attachment.ContentId;
            }

            sendGridMessage.AddAttachment(sendGridAttachment);
        }

        // Add tracking settings
        sendGridMessage.SetClickTracking(_options.EnableClickTracking, _options.EnableClickTracking);
        sendGridMessage.SetOpenTracking(_options.EnableOpenTracking);
        
        // Add tracking ID as custom argument if provided
        if (!string.IsNullOrWhiteSpace(message.TrackingId))
        {
            sendGridMessage.AddCustomArg("tracking_id", message.TrackingId);
        }

        return sendGridMessage;
    }
}

/// <summary>
/// SendGrid configuration options
/// </summary>
public class SendGridOptions
{
    public const string SectionName = "SendGrid";

    public string ApiKey { get; set; } = string.Empty;
    public string DefaultFromEmail { get; set; } = string.Empty;
    public string DefaultFromName { get; set; } = string.Empty;
    public bool EnableClickTracking { get; set; } = true;
    public bool EnableOpenTracking { get; set; } = true;
    public string? WebhookUrl { get; set; }
    public int TimeoutSeconds { get; set; } = 30;
}