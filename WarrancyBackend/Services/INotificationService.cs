using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WarrancyBackend.Notification;
using NotificationModel = WarrancyBackend.Notification.Notification;

namespace WarrancyBackend.Services
{
    public interface INotificationService
    {
        Task<NotificationModel?> GetNotificationAsync(Guid id);
        Task<IEnumerable<NotificationModel>> GetUserNotificationsAsync(Guid userId, int skip = 0, int take = 50);
        Task<int> GetUnreadCountAsync(Guid userId);
        Task<NotificationModel> CreateNotificationAsync(NotificationModel notification);
        Task MarkAsReadAsync(Guid id);
        Task MarkAllAsReadAsync(Guid userId);
        Task DeleteNotificationAsync(Guid id);
        Task DeleteAllByUserAsync(Guid userId);

        Task<IEnumerable<NotificationPreference>> GetPreferencesAsync(Guid userId);
        Task SavePreferencesAsync(Guid userId, IEnumerable<NotificationPreference> preferences);
    }
}
