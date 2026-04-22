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
                            Body = "{\"message\":{\"notification\":{\"title\":\"$(title)\",\"body\":\"$(body)\"},\"android\":{\"notification\":{\"sound\":\"default\"}},\"data\":{\"notificationId\":\"$(notificationId)\",\"type\":\"$(type)\"}}}"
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
                                { "apns-push-type", "alert" },
                                { "apns-topic", "com.warrancy.mobile" }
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
                _logger.LogInformation("[PushService] Device registered for user {UserId} on {Platform} (installationId: {InstallationId}, tag: {Tag}, templateBody: {TemplateBody})",
                    userId, platform, installation.InstallationId, tag, installation.Templates["default"].Body);

                // Verify the installation was persisted
                try
                {
                    var saved = await _hubClient.GetInstallationAsync(installation.InstallationId);
                    _logger.LogInformation("[PushService] Verified installation {InstallationId} exists in hub — platform: {Platform}, pushChannel length: {PushChannelLength}",
                        saved.InstallationId, saved.Platform, saved.PushChannel?.Length ?? 0);
                }
                catch (Exception verifyEx)
                {
                    _logger.LogWarning(verifyEx, "[PushService] Could not verify installation {InstallationId} — it may not have propagated yet", installation.InstallationId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushService] Error registering device for user {UserId} on {Platform}. Token length: {TokenLength}",
                    userId, platform, pushToken?.Length ?? 0);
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

            var tag = $"userId:{userId}";
            var escapedTitle = JsonEscape(title);
            var escapedBody = JsonEscape(body);
            var notificationId = data?.GetValueOrDefault("notificationId") ?? "";
            var type = data?.GetValueOrDefault("type") ?? "";
            var badgeCountStr = data?.GetValueOrDefault("badge") ?? "1";
            var badgeCount = int.TryParse(badgeCountStr, out var bc) && bc >= 0 ? bc : 1;

            // Send native notifications per platform instead of using templates.
            // Template sends fail because Azure NH SDK does not reliably persist
            // template headers (like apns-topic) through the installation API,
            // causing APNs to silently drop messages.

            // APNs (iOS)
            try
            {
                var apnsPayload = $"{{\"aps\":{{\"alert\":{{\"title\":\"{escapedTitle}\",\"body\":\"{escapedBody}\"}},\"sound\":\"default\",\"badge\":{badgeCount},\"content-available\":1}},\"notificationId\":\"{notificationId}\",\"type\":\"{type}\"}}";

                var apnsOutcome = await _hubClient.SendAppleNativeNotificationAsync(apnsPayload, tag);
                _logger.LogInformation(
                    "[PushService] APNs push to {UserId}: TrackingId={TrackingId}, State={State}, Success={Success}, Failure={Failure}",
                    userId, apnsOutcome.TrackingId, apnsOutcome.State, apnsOutcome.Success, apnsOutcome.Failure);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushService] APNs send failed for user {UserId}", userId);
            }

            // FCM V1 (Android)
            try
            {
                var fcmPayload = $"{{\"message\":{{\"notification\":{{\"title\":\"{escapedTitle}\",\"body\":\"{escapedBody}\"}},\"android\":{{\"notification\":{{\"sound\":\"default\"}}}},\"data\":{{\"notificationId\":\"{notificationId}\",\"type\":\"{type}\"}}}}}}";

                var fcmOutcome = await _hubClient.SendFcmV1NativeNotificationAsync(fcmPayload, tag);
                _logger.LogInformation(
                    "[PushService] FCM push to {UserId}: TrackingId={TrackingId}, State={State}, Success={Success}, Failure={Failure}",
                    userId, fcmOutcome.TrackingId, fcmOutcome.State, fcmOutcome.Success, fcmOutcome.Failure);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushService] FCM send failed for user {UserId}", userId);
            }
        }

        public async Task SendNativePushAsync(Guid userId, string title, string body, int badgeCount = 1)
        {
            if (_hubClient == null)
            {
                _logger.LogWarning("[PushService] Hub not configured - skipping native push send.");
                return;
            }

            var tag = $"userId:{userId}";

            // Send native APNs notification (same format that works from portal)
            var apnsPayload = $"{{\"aps\":{{\"alert\":{{\"title\":\"{JsonEscape(title)}\",\"body\":\"{JsonEscape(body)}\"}},\"sound\":\"default\",\"badge\":{badgeCount}}}}}";

            _logger.LogInformation("[PushService] Sending NATIVE APNs push to tag {Tag}. Payload: {Payload}", tag, apnsPayload);

            try
            {
                var apnsOutcome = await _hubClient.SendAppleNativeNotificationAsync(apnsPayload, tag);
                _logger.LogInformation(
                    "[PushService] Native APNs result: TrackingId={TrackingId}, State={State}, Success={Success}, Failure={Failure}",
                    apnsOutcome.TrackingId, apnsOutcome.State, apnsOutcome.Success, apnsOutcome.Failure);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushService] Native APNs send failed for user {UserId}", userId);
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

        public async Task<Dictionary<string, object?>> GetDiagnosticsAsync(Guid userId)
        {
            var diagnostics = new Dictionary<string, object?>
            {
                { "hubConfigured", _hubClient != null },
                { "userId", userId },
                { "timestamp", DateTime.UtcNow }
            };

            if (_hubClient == null)
                return diagnostics;

            var installations = new List<Dictionary<string, object?>>();
            foreach (var platform in new[] { "fcm", "apns", "wns" })
            {
                var installationId = $"{userId}-{platform}";
                try
                {
                    var inst = await _hubClient.GetInstallationAsync(installationId);
                    installations.Add(new Dictionary<string, object?>
                    {
                        { "installationId", inst.InstallationId },
                        { "platform", inst.Platform.ToString() },
                        { "pushChannelLength", inst.PushChannel?.Length ?? 0 },
                        { "pushChannelPrefix", inst.PushChannel?[..Math.Min(20, inst.PushChannel.Length)] + "..." },
                        { "tags", inst.Tags },
                        { "templates", inst.Templates?.ToDictionary(
                            t => t.Key,
                            t => new Dictionary<string, object?>
                            {
                                { "body", t.Value.Body },
                                { "headers", t.Value.Headers }
                            }) },
                        { "expirationTime", inst.ExpirationTime }
                    });
                }
                catch (Microsoft.Azure.NotificationHubs.Messaging.MessagingEntityNotFoundException)
                {
                    installations.Add(new Dictionary<string, object?>
                    {
                        { "installationId", installationId },
                        { "platform", platform },
                        { "status", "NOT_FOUND" }
                    });
                }
                catch (Exception ex)
                {
                    installations.Add(new Dictionary<string, object?>
                    {
                        { "installationId", installationId },
                        { "platform", platform },
                        { "status", "ERROR" },
                        { "error", ex.Message }
                    });
                }
            }

            diagnostics["installations"] = installations;
            return diagnostics;
        }

        public async Task<Dictionary<string, object?>> ForceUpdateTemplatesAsync(Guid userId)
        {
            var results = new Dictionary<string, object?>();

            if (_hubClient == null)
            {
                results["error"] = "Hub not configured";
                return results;
            }

            // Define the correct templates
            var correctTemplates = new Dictionary<string, (NotificationPlatform platform, InstallationTemplate template)>
            {
                ["apns"] = (NotificationPlatform.Apns, new InstallationTemplate
                {
                    Body = "{\"aps\":{\"alert\":{\"title\":\"$(title)\",\"body\":\"$(body)\"},\"sound\":\"default\",\"badge\":$(badge),\"content-available\":1},\"notificationId\":\"$(notificationId)\",\"type\":\"$(type)\"}",
                    Headers = new Dictionary<string, string>
                    {
                        { "apns-priority", "10" },
                        { "apns-push-type", "alert" },
                        { "apns-topic", "com.warrancy.mobile" }
                    }
                }),
                ["fcm"] = (NotificationPlatform.FcmV1, new InstallationTemplate
                {
                    Body = "{\"message\":{\"notification\":{\"title\":\"$(title)\",\"body\":\"$(body)\"},\"android\":{\"notification\":{\"sound\":\"default\"}},\"data\":{\"notificationId\":\"$(notificationId)\",\"type\":\"$(type)\"}}}"
                })
            };

            foreach (var (platform, def) in correctTemplates)
            {
                var installationId = $"{userId}-{platform}";
                try
                {
                    var inst = await _hubClient.GetInstallationAsync(installationId);

                    // Patch the templates
                    inst.Templates = new Dictionary<string, InstallationTemplate>
                    {
                        ["default"] = def.template
                    };

                    await _hubClient.CreateOrUpdateInstallationAsync(inst);

                    results[platform] = new Dictionary<string, object?>
                    {
                        { "status", "UPDATED" },
                        { "newBody", def.template.Body },
                        { "newHeaders", def.template.Headers }
                    };

                    _logger.LogInformation("[PushService] Force-updated template for {InstallationId}", installationId);
                }
                catch (Microsoft.Azure.NotificationHubs.Messaging.MessagingEntityNotFoundException)
                {
                    results[platform] = new Dictionary<string, object?> { { "status", "NOT_FOUND" } };
                }
                catch (Exception ex)
                {
                    results[platform] = new Dictionary<string, object?> { { "status", "ERROR" }, { "error", ex.Message } };
                    _logger.LogError(ex, "[PushService] Error force-updating {InstallationId}", installationId);
                }
            }

            return results;
        }
    }
}
