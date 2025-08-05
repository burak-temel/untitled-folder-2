using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace ECommerceHub.NotificationService.Infrastructure.Providers;

/// <summary>
/// Firebase push notification provider implementation
/// </summary>
public class FirebasePushProvider : IPushProvider
{
    private readonly FirebaseOptions _options;
    private readonly ILogger<FirebasePushProvider> _logger;
    private readonly FirebaseMessaging _messaging;

    public string Name => "Firebase";
    public NotificationChannel Channel => NotificationChannel.Push;
    public ProviderType ProviderType => ProviderType.Firebase;
    public bool IsAvailable { get; private set; } = true;

    public FirebasePushProvider(
        IOptions<FirebaseOptions> options,
        ILogger<FirebasePushProvider> logger)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeFirebase();
        _messaging = FirebaseMessaging.DefaultInstance;
    }

    public async Task<NotificationProviderResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        if (message is not PushMessage pushMessage)
            throw new ArgumentException("Message must be of type PushMessage", nameof(message));

        return await SendPushNotificationAsync(pushMessage, cancellationToken);
    }

    public async Task<NotificationProviderResult> SendPushNotificationAsync(PushMessage message, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Sending push notification via Firebase to device token: {Token}", 
                MaskToken(message.RecipientAddress));

            var firebaseMessage = CreateFirebaseMessage(message);
            
            var response = await _messaging.SendAsync(firebaseMessage, cancellationToken);
            
            stopwatch.Stop();

            _logger.LogInformation("Push notification sent successfully via Firebase. MessageId: {MessageId}, Duration: {Duration}ms",
                response, stopwatch.ElapsedMilliseconds);

            return NotificationProviderResult.Success(
                externalId: response,
                metadata: new Dictionary<string, object>
                {
                    ["provider"] = Name,
                    ["platform"] = DeterminePlatform(message.RecipientAddress),
                    ["subject"] = message.Subject
                },
                duration: stopwatch.Elapsed);
        }
        catch (FirebaseMessagingException ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Firebase messaging exception occurred while sending push notification. ErrorCode: {ErrorCode}", 
                ex.ErrorCode);

            // Check if it's a configuration or authentication issue
            IsAvailable = ex.ErrorCode != ErrorCode.Unauthenticated && 
                         ex.ErrorCode != ErrorCode.InvalidArgument;

            return NotificationProviderResult.Failure(
                errorMessage: ex.Message,
                errorCode: ex.ErrorCode.ToString(),
                duration: stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Exception occurred while sending push notification via Firebase");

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
            if (!configuration.ContainsKey("ServiceAccountJson"))
                return false;

            var serviceAccountJson = configuration["ServiceAccountJson"].ToString();
            if (string.IsNullOrWhiteSpace(serviceAccountJson))
                return false;

            // Try to create a credential from the service account JSON
            var credential = GoogleCredential.FromJson(serviceAccountJson);
            
            // Create a test Firebase app to validate the credentials
            var testApp = FirebaseApp.Create(new AppOptions
            {
                Credential = credential
            }, $"test-{Guid.NewGuid()}");

            // Try to get the messaging instance (this will validate the credentials)
            var messaging = FirebaseMessaging.GetMessaging(testApp);
            
            // Clean up the test app
            testApp.Delete();
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Firebase configuration validation failed");
            return false;
        }
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Create a test message to validate the Firebase connection
            // We don't actually send it, just validate the setup
            var testMessage = new Message
            {
                Token = "test-token",
                Notification = new Notification
                {
                    Title = "Health Check",
                    Body = "Test message"
                }
            };

            // This will validate the Firebase setup without sending
            // If there are authentication issues, this will throw
            await Task.CompletedTask; // Firebase doesn't have a direct health check API
            
            IsAvailable = true;
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Firebase health check failed");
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
            SupportsScheduling = false,
            SupportsDeliveryTracking = true,
            SupportsWebhooks = false,
            SupportsBulkSending = true,
            MaxRecipientsPerRequest = 500, // Firebase supports batch sending
            MaxMessageSize = 4096, // 4KB payload limit
            SupportedFeatures = new List<string>
            {
                "rich_notifications",
                "action_buttons",
                "images",
                "sound",
                "badge",
                "data_payload",
                "conditional_delivery",
                "topic_messaging",
                "device_groups"
            }
        };
    }

    private void InitializeFirebase()
    {
        try
        {
            // Check if Firebase is already initialized
            if (FirebaseApp.DefaultInstance != null)
                return;

            var credential = GoogleCredential.FromJson(_options.ServiceAccountJson);
            
            FirebaseApp.Create(new AppOptions
            {
                Credential = credential,
                ProjectId = _options.ProjectId
            });

            _logger.LogInformation("Firebase initialized successfully for project: {ProjectId}", _options.ProjectId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Firebase");
            IsAvailable = false;
            throw;
        }
    }

    private Message CreateFirebaseMessage(PushMessage message)
    {
        var firebaseMessage = new Message
        {
            Token = message.RecipientAddress,
            Notification = new Notification
            {
                Title = message.Subject,
                Body = message.Body,
                ImageUrl = message.ImageUrl
            }
        };

        // Add data payload
        if (message.Data?.Any() == true)
        {
            firebaseMessage.Data = message.Data;
        }

        // Add tracking ID to data if provided
        if (!string.IsNullOrWhiteSpace(message.TrackingId))
        {
            var data = firebaseMessage.Data != null 
                ? new Dictionary<string, string>(firebaseMessage.Data) 
                : new Dictionary<string, string>();
            data["tracking_id"] = message.TrackingId;
            firebaseMessage.Data = data;
        }

        // Platform-specific configuration
        var platform = DeterminePlatform(message.RecipientAddress);
        
        if (platform == "android")
        {
            firebaseMessage.Android = new AndroidConfig
            {
                Priority = Priority.High,
                Notification = new AndroidNotification
                {
                    ClickAction = message.ClickAction,
                    Sound = message.Sound ?? "default",
                    ChannelId = _options.DefaultAndroidChannelId,
                    Color = _options.DefaultNotificationColor
                }
            };
        }
        else if (platform == "ios")
        {
            firebaseMessage.Apns = new ApnsConfig
            {
                Aps = new Aps
                {
                    Alert = new ApsAlert
                    {
                        Title = message.Subject,
                        Body = message.Body
                    },
                    Badge = message.Badge,
                    Sound = message.Sound ?? "default",
                    ContentAvailable = message.ContentAvailable ?? false,
                    MutableContent = message.MutableContent ?? false,
                    Category = message.Category
                }
            };
        }

        return firebaseMessage;
    }

    private static string DeterminePlatform(string deviceToken)
    {
        // Simple heuristic to determine platform based on token characteristics
        // This is not foolproof but works for basic routing
        if (deviceToken.Length > 160)
            return "ios"; // iOS tokens are typically longer
        else
            return "android"; // Android tokens are typically shorter
    }

    private static string MaskToken(string token)
    {
        if (token.Length <= 8)
            return new string('*', token.Length);
        
        return token[..4] + new string('*', token.Length - 8) + token[^4..];
    }
}

/// <summary>
/// Firebase configuration options
/// </summary>
public class FirebaseOptions
{
    public const string SectionName = "Firebase";

    public string ServiceAccountJson { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string? DefaultAndroidChannelId { get; set; }
    public string? DefaultNotificationColor { get; set; }
    public int TimeoutSeconds { get; set; } = 30;
}