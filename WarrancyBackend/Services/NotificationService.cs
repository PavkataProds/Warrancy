using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using WarrancyBackend.Notification;
using WarrancyBackend.Repositories;
using NotificationModel = WarrancyBackend.Notification.Notification;

namespace WarrancyBackend.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationService(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        public async Task<NotificationModel?> GetNotificationAsync(Guid id)
        {
            return await _notificationRepository.GetByIdAsync(id);
        }

        public async Task<IEnumerable<NotificationModel>> GetUserNotificationsAsync(Guid userId, int skip = 0, int take = 50)
        {
            return await _notificationRepository.GetByUserIdAsync(userId, skip, take);
        }

        public async Task<int> GetUnreadCountAsync(Guid userId)
        {
            return await _notificationRepository.GetUnreadCountAsync(userId);
        }

        public async Task<NotificationModel> CreateNotificationAsync(NotificationModel notification)
        {
            Debug.WriteLine($"[Backend] Creating notification for user {notification.UserId}: {notification.Title}");
            await _notificationRepository.AddAsync(notification);
            return notification;
        }

        public async Task MarkAsReadAsync(Guid id)
        {
            Debug.WriteLine($"[Backend] Marking notification {id} as read");
            await _notificationRepository.MarkAsReadAsync(id);
        }

        public async Task MarkAllAsReadAsync(Guid userId)
        {
            Debug.WriteLine($"[Backend] Marking all notifications as read for user {userId}");
            await _notificationRepository.MarkAllAsReadAsync(userId);
        }

        public async Task DeleteNotificationAsync(Guid id)
        {
            Debug.WriteLine($"[Backend] Deleting notification {id}");
            await _notificationRepository.DeleteAsync(id);
        }

        public async Task DeleteAllByUserAsync(Guid userId)
        {
            Debug.WriteLine($"[Backend] Deleting all notifications for user {userId}");
            await _notificationRepository.DeleteAllByUserAsync(userId);
        }

        public async Task<IEnumerable<NotificationPreference>> GetPreferencesAsync(Guid userId)
        {
            var prefs = await _notificationRepository.GetPreferencesAsync(userId);
            var prefList = new List<NotificationPreference>(prefs);

            // If no preferences exist yet, return defaults
            if (prefList.Count == 0)
            {
                prefList = GetDefaultPreferences(userId);
            }

            return prefList;
        }

        public async Task SavePreferencesAsync(Guid userId, IEnumerable<NotificationPreference> preferences)
        {
            Debug.WriteLine($"[Backend] Saving notification preferences for user {userId}");
            await _notificationRepository.SavePreferencesAsync(userId, preferences);
        }

        private static List<NotificationPreference> GetDefaultPreferences(Guid userId)
        {
            return new List<NotificationPreference>
            {
                new() { UserId = userId, NotificationType = NotificationType.WarrantyExpiring, IsEnabled = true, ReminderDays = "30,14,1", PushEnabled = true },
                new() { UserId = userId, NotificationType = NotificationType.CertificateExpiring, IsEnabled = true, ReminderDays = "30,14,1", PushEnabled = true },
                new() { UserId = userId, NotificationType = NotificationType.ContractEnding, IsEnabled = true, ReminderDays = "30,14,1", PushEnabled = true },
                new() { UserId = userId, NotificationType = NotificationType.InvoiceDue, IsEnabled = false, ReminderDays = "7,1", PushEnabled = true },
                new() { UserId = userId, NotificationType = NotificationType.DocumentUploaded, IsEnabled = true, ReminderDays = "", PushEnabled = false },
                new() { UserId = userId, NotificationType = NotificationType.SubscriptionExpiring, IsEnabled = true, ReminderDays = "14,7,1", PushEnabled = true },
                new() { UserId = userId, NotificationType = NotificationType.SystemAnnouncement, IsEnabled = true, ReminderDays = "", PushEnabled = true },
            };
        }
    }
}
