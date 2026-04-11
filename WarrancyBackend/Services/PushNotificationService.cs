using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Azure.NotificationHubs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace WarrancyBackend.Services
{
    public class PushNotificationService : IPushNotificationService
    {
        private readonly NotificationHubClient _hubClient;
        private readonly ILogger<PushNotificationService> _logger;

        public PushNotificationService(IConfiguration configuration, ILogger<PushNotificationService> logger)
        {
            _logger = logger;
            var connectionString = configuration["AzureNotificationHub:ConnectionString"];
            var hubName = configuration["AzureNotificationHub:HubName"];

            if (string.IsNullOrEmpty(connectionString) || string.IsNullOrEmpty(hubName))
            {
                _logger.LogWarning("[PushService] Azure Notification Hub is not configured. Push notifications will be disabled.");
                _hubClient = null!;
            }
            else
            {
                _hubClient = NotificationHubClient.CreateClientFromConnectionString(connectionString, hubName);
                _logger.LogInformation("[PushService] Initialized with hub: {HubName}", hubName);
            }
        }

        public async Task RegisterDeviceAsync(Guid userId, string platform, string pushToken)
        {
            if (_hubClient == null)
            {
                _logger.LogWarning("[PushService] Hub not configured - skipping device registration.");
                return;
            }

            var tag = $"userId:{userId}";

            try
            {
                var installation = new Installation
                {
                    InstallationId = $"{userId}-{platform}",
                    PushChannel = pushToken,
                    Tags = new List<string> { tag },
                    Templates = new Dictionary<string, InstallationTemplate>()
                };

                switch (platform.ToLowerInvariant())
                {
                    case "fcm":
                    case "android":
                        installation.Platform = NotificationPlatform.FcmV1;
                        installation.Templates["default"] = new InstallationTemplate
                        {
                            Body = "{\"notification\":{\"title\":\"$(title)\",\"body\":\"$(body)\",\"sound\":\"default\"},\"data\":{\"notificationId\":\"$(notificationId)\",\"type\":\"$(type)\"}}"
                        };
                        break;

                    case "apns":
                    case "ios":
                        installation.Platform = NotificationPlatform.Apns;
                        installation.Templates["default"] = new InstallationTemplate
                        {
                            Body = "{\"aps\":{\"alert\":{\"title\":\"$(title)\",\"body\":\"$(body)\"},\"sound\":\"default\",\"badge\":$(badge),\"content-available\":1},\"notificationId\":\"$(notificationId)\",\"type\":\"$(type)\"}",
                            Headers = new Dictionary<string, string>
                            {
                                { "apns-priority", "10" },
                                { "apns-push-type", "alert" }
                            }
                        };
                        break;

                    case "wns":
                    case "windows":
                        installation.Platform = NotificationPlatform.Wns;
                        installation.Templates["default"] = new InstallationTemplate
                        {
                            Body = "<toast><visual><binding template=\"ToastText02\"><text id=\"1\">$(title)</text><text id=\"2\">$(body)</text></binding></visual></toast>",
                            Headers = new Dictionary<string, string>
                            {
                                { "X-WNS-Type", "wns/toast" }
                            }
                        };
                        break;

                    default:
                        _logger.LogWarning("[PushService] Unknown platform: {Platform}", platform);
                        return;
                }

                await _hubClient.CreateOrUpdateInstallationAsync(installation);
                _logger.LogInformation("[PushService] Device registered for user {UserId} on {Platform} (installationId: {InstallationId})",
                    userId, platform, installation.InstallationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushService] Error registering device for user {UserId} on {Platform}", userId, platform);
                throw;
            }
        }

        public async Task SendPushAsync(Guid userId, string title, string body, Dictionary<string, string>? data = null)
        {
            if (_hubClient == null)
            {
                _logger.LogWarning("[PushService] Hub not configured - skipping push send.");
                return;
            }

            try
            {
                var tag = $"userId:{userId}";

                // Azure NH template substitution does a literal string replacement —
                // it does NOT JSON-escape values.  If title or body contain characters
                // like " or \ the resulting payload becomes invalid JSON and the push
                // is silently rejected by FCM / APNs.  Escape them here.
                var properties = new Dictionary<string, string>
                {
                    { "title", JsonEscape(title) },
                    { "body", JsonEscape(body) },
                    { "badge", "1" },
                    { "notificationId", data?.GetValueOrDefault("notificationId") ?? "" },
                    { "type", data?.GetValueOrDefault("type") ?? "" }
                };

                var outcome = await _hubClient.SendTemplateNotificationAsync(properties, tag);
                _logger.LogInformation("[PushService] Push sent to user {UserId}: {Title} (TrackingId: {TrackingId})",
                    userId, title, outcome.TrackingId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushService] Error sending push to user {UserId}", userId);
            }
        }

        /// <summary>
        /// Escapes a string so it is safe inside a JSON string value.
        /// Azure NH template substitution is a raw text replacement, so we
        /// must pre-escape any characters that would break the JSON payload.
        /// </summary>
        private static string JsonEscape(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }

        public async Task UnregisterDeviceAsync(Guid userId)
        {
            if (_hubClient == null)
            {
                _logger.LogWarning("[PushService] Hub not configured - skipping device unregistration.");
                return;
            }

            try
            {
                foreach (var platform in new[] { "fcm", "apns", "wns" })
                {
                    var installationId = $"{userId}-{platform}";
                    try
                    {
                        await _hubClient.DeleteInstallationAsync(installationId);
                        _logger.LogInformation("[PushService] Unregistered {Platform} device for user {UserId}", platform, userId);
                    }
                    catch (Exception)
                    {
                        // Installation may not exist for all platforms - that's fine
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushService] Error unregistering devices for user {UserId}", userId);
            }
        }
    }
}
