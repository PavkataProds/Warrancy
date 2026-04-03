using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Azure.NotificationHubs;
using Microsoft.Extensions.Configuration;

namespace WarrancyBackend.Services
{
    public class PushNotificationService : IPushNotificationService
    {
        private readonly NotificationHubClient _hubClient;

        public PushNotificationService(IConfiguration configuration)
        {
            var connectionString = configuration["AzureNotificationHub:ConnectionString"];
            var hubName = configuration["AzureNotificationHub:HubName"];

            if (string.IsNullOrEmpty(connectionString) || string.IsNullOrEmpty(hubName))
            {
                Debug.WriteLine("[PushService] WARNING: Azure Notification Hub is not configured. Push notifications will be disabled.");
                _hubClient = null!;
            }
            else
            {
                _hubClient = NotificationHubClient.CreateClientFromConnectionString(connectionString, hubName);
                Debug.WriteLine($"[PushService] Initialized with hub: {hubName}");
            }
        }

        public async Task RegisterDeviceAsync(Guid userId, string platform, string pushToken)
        {
            if (_hubClient == null)
            {
                Debug.WriteLine("[PushService] Hub not configured — skipping device registration.");
                return;
            }

            var tag = $"userId:{userId}";
            var tags = new HashSet<string> { tag };

            try
            {
                // Use an installation-based approach (recommended by Azure NH)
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
                            Body = "{\"notification\":{\"title\":\"$(title)\",\"body\":\"$(body)\"},\"data\":{\"notificationId\":\"$(notificationId)\",\"type\":\"$(type)\"}}"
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
                        Debug.WriteLine($"[PushService] Unknown platform: {platform}");
                        return;
                }

                await _hubClient.CreateOrUpdateInstallationAsync(installation);
                Debug.WriteLine($"[PushService] Device registered for user {userId} on {platform}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PushService] Error registering device: {ex.Message}");
            }
        }

        public async Task SendPushAsync(Guid userId, string title, string body, Dictionary<string, string>? data = null)
        {
            if (_hubClient == null)
            {
                Debug.WriteLine("[PushService] Hub not configured — skipping push send.");
                return;
            }

            try
            {
                var tag = $"userId:{userId}";
                var properties = new Dictionary<string, string>
                {
                    { "title", title },
                    { "body", body },
                    { "badge", "1" },
                    { "notificationId", data?.GetValueOrDefault("notificationId") ?? "" },
                    { "type", data?.GetValueOrDefault("type") ?? "" }
                };

                var outcome = await _hubClient.SendTemplateNotificationAsync(properties, tag);
                Debug.WriteLine($"[PushService] Push sent to user {userId}: {title} (TrackingId: {outcome.TrackingId})");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PushService] Error sending push to user {userId}: {ex.Message}");
            }
        }

        public async Task UnregisterDeviceAsync(Guid userId)
        {
            if (_hubClient == null)
            {
                Debug.WriteLine("[PushService] Hub not configured — skipping device unregistration.");
                return;
            }

            try
            {
                // Remove installations for all platforms
                foreach (var platform in new[] { "fcm", "apns", "wns" })
                {
                    var installationId = $"{userId}-{platform}";
                    try
                    {
                        await _hubClient.DeleteInstallationAsync(installationId);
                        Debug.WriteLine($"[PushService] Unregistered {platform} device for user {userId}");
                    }
                    catch (Exception)
                    {
                        // Installation may not exist for all platforms — that's fine
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PushService] Error unregistering devices for user {userId}: {ex.Message}");
            }
        }
    }
}
