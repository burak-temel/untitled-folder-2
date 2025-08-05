using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using Twilio;
using Twilio.Rest.Api.V2010;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace ECommerceHub.NotificationService.Infrastructure.Providers;

/// <summary>
/// Twilio SMS provider implementation
/// </summary>
public class TwilioSmsProvider : ISmsProvider
{
    private readonly TwilioOptions _options;
    private readonly ILogger<TwilioSmsProvider> _logger;

    public string Name => "Twilio";
    public NotificationChannel Channel => NotificationChannel.SMS;
    public ProviderType ProviderType => ProviderType.Twilio;
    public bool IsAvailable { get; private set; } = true;

    public TwilioSmsProvider(
        IOptions<TwilioOptions> options,
        ILogger<TwilioSmsProvider> logger)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Initialize Twilio client
        TwilioClient.Init(_options.AccountSid, _options.AuthToken);
    }

    public async Task<NotificationProviderResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        if (message is not SmsMessage smsMessage)
            throw new ArgumentException("Message must be of type SmsMessage", nameof(message));

        return await SendSmsAsync(smsMessage, cancellationToken);
    }

    public async Task<NotificationProviderResult> SendSmsAsync(SmsMessage message, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Sending SMS via Twilio to {Recipient}", message.RecipientAddress);

            var createMessageOptions = new CreateMessageOptions(new PhoneNumber(message.RecipientAddress))
            {
                From = new PhoneNumber(message.SenderId ?? _options.DefaultFromNumber),
                Body = message.Body
            };

            // Set scheduled send time if provided
            if (message.ScheduledAt.HasValue)
            {
                createMessageOptions.SendAt = message.ScheduledAt.Value;
            }

            // Add status callback URL for delivery tracking
            if (!string.IsNullOrWhiteSpace(_options.StatusCallbackUrl))
            {
                createMessageOptions.StatusCallback = new Uri(_options.StatusCallbackUrl);
            }

            var twilioMessage = await MessageResource.CreateAsync(createMessageOptions);
            
            stopwatch.Stop();

            if (twilioMessage.ErrorCode == null)
            {
                _logger.LogInformation("SMS sent successfully via Twilio. MessageSid: {MessageSid}, Status: {Status}, Duration: {Duration}ms",
                    twilioMessage.Sid, twilioMessage.Status, stopwatch.ElapsedMilliseconds);

                return NotificationProviderResult.Success(
                    externalId: twilioMessage.Sid,
                    metadata: new Dictionary<string, object>
                    {
                        ["provider"] = Name,
                        ["recipient"] = message.RecipientAddress,
                        ["status"] = twilioMessage.Status.ToString(),
                        ["segments"] = twilioMessage.NumSegments,
                        ["direction"] = twilioMessage.Direction.ToString()
                    },
                    duration: stopwatch.Elapsed);
            }
            else
            {
                _logger.LogError("Twilio SMS failed. ErrorCode: {ErrorCode}, ErrorMessage: {ErrorMessage}", 
                    twilioMessage.ErrorCode, twilioMessage.ErrorMessage);

                return NotificationProviderResult.Failure(
                    errorMessage: twilioMessage.ErrorMessage ?? "Unknown Twilio error",
                    errorCode: twilioMessage.ErrorCode?.ToString(),
                    duration: stopwatch.Elapsed);
            }
        }
        catch (Twilio.Exceptions.ApiException ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Twilio API exception occurred while sending SMS to {Recipient}. Code: {Code}", 
                message.RecipientAddress, ex.Code);

            // Check if it's an authentication issue
            IsAvailable = ex.Code != 20003; // Invalid Account Sid or Auth Token

            return NotificationProviderResult.Failure(
                errorMessage: ex.Message,
                errorCode: ex.Code.ToString(),
                httpStatusCode: ex.Status,
                duration: stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Exception occurred while sending SMS via Twilio to {Recipient}", 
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
            if (!configuration.ContainsKey("AccountSid") || !configuration.ContainsKey("AuthToken"))
                return false;

            var accountSid = configuration["AccountSid"].ToString();
            var authToken = configuration["AuthToken"].ToString();

            if (string.IsNullOrWhiteSpace(accountSid) || string.IsNullOrWhiteSpace(authToken))
                return false;

            // Test the credentials by trying to fetch account information
            TwilioClient.Init(accountSid, authToken);
            
            var account = await AccountResource.FetchAsync();
            
            return account != null && account.Status == AccountResource.StatusEnum.Active;
        }
        catch (Twilio.Exceptions.ApiException ex)
        {
            _logger.LogWarning("Twilio configuration validation failed: {Message}", ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Twilio configuration validation failed");
            return false;
        }
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Check account status
            var account = await AccountResource.FetchAsync();
            
            var isHealthy = account?.Status == AccountResource.StatusEnum.Active;
            IsAvailable = isHealthy;
            
            return isHealthy;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Twilio health check failed");
            IsAvailable = false;
            return false;
        }
    }

    public ProviderCapabilities GetCapabilities()
    {
        return new ProviderCapabilities
        {
            SupportsHtml = false,
            SupportsAttachments = false,
            SupportsScheduling = true,
            SupportsDeliveryTracking = true,
            SupportsWebhooks = true,
            SupportsBulkSending = false, // Twilio requires individual API calls for each SMS
            MaxRecipientsPerRequest = 1,
            MaxMessageSize = 1600, // SMS message size in characters
            SupportedFeatures = new List<string>
            {
                "delivery_tracking",
                "webhooks",
                "scheduling",
                "unicode",
                "shortcodes",
                "longcodes"
            }
        };
    }
}

/// <summary>
/// Twilio configuration options
/// </summary>
public class TwilioOptions
{
    public const string SectionName = "Twilio";

    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string DefaultFromNumber { get; set; } = string.Empty;
    public string? StatusCallbackUrl { get; set; }
    public int TimeoutSeconds { get; set; } = 30;
    public bool EnableDeliveryTracking { get; set; } = true;
}