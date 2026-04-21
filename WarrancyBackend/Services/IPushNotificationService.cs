using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace WarrancyBackend.Services
{
    public interface IPushNotificationService
    {
        Task RegisterDeviceAsync(Guid userId, string platform, string pushToken);
        Task SendPushAsync(Guid userId, string title, string body, Dictionary<string, string>? data = null);
        Task SendNativePushAsync(Guid userId, string title, string body, int badgeCount = 1);
        Task UnregisterDeviceAsync(Guid userId);
        Task<Dictionary<string, object?>> GetDiagnosticsAsync(Guid userId);
        Task<Dictionary<string, object?>> ForceUpdateTemplatesAsync(Guid userId);
    }
}
