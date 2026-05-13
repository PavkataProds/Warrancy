using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using WarrancyBackend.Document.Element;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Notification;
using WarrancyBackend.Repositories;
using NotificationModel = WarrancyBackend.Notification.Notification;

namespace WarrancyBackend.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly IDocumentRepository _documentRepository;

        public NotificationService(INotificationRepository notificationRepository, IDocumentRepository documentRepository)
        {
            _notificationRepository = notificationRepository;
            _documentRepository = documentRepository;
        }

        public async Task<NotificationModel?> GetNotificationAsync(Guid id)
        {
            return await _notificationRepository.GetByIdAsync(id);
        }

        public async Task<IEnumerable<NotificationModel>> GetUserNotificationsAsync(Guid userId, int skip = 0, int take = 50)
        {
            List<NotificationModel> notifications;
            try
            {
                notifications = (await _notificationRepository.GetByUserIdAsync(userId, skip, take)).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NotificationService] Failed to fetch notifications for user {userId}: {ex.Message}");
                return Enumerable.Empty<NotificationModel>();
            }

            // Enrich DocumentImageUrl live from the document's elements so existing
            // DB rows (which have DocumentImageUrl = NULL) show the correct photo.
            // Each document is wrapped individually so one failure never affects others.
            try
            {
                var docIds = notifications
                    .Where(n => n.RelatedDocumentId.HasValue)
                    .Select(n => n.RelatedDocumentId!.Value)
                    .Distinct()
                    .ToList();

                foreach (var docId in docIds)
                {
                    try
                    {
                        var doc = await _documentRepository.GetByIdAsync(docId);
                        if (doc == null) continue;

                        var imageUrl = doc.Elements.OfType<ImageElement>().FirstOrDefault()?.ImageUrl;
                        if (imageUrl != null)
                        {
                            foreach (var n in notifications.Where(n => n.RelatedDocumentId == docId))
                                n.DocumentImageUrl = imageUrl;
                        }

                        // Live-patch the document name in stored message text so renames
                        // are reflected immediately without requiring a DB migration.
                        var currentName = doc is Warranty w ? w.ProductName : doc.Title;
                        if (!string.IsNullOrEmpty(currentName))
                        {
                            foreach (var n in notifications.Where(n => n.RelatedDocumentId == docId))
                            {
                                var storedNameMatch = Regex.Match(n.Message ?? "", "\"([^\"]+)\"");
                                if (storedNameMatch.Success)
                                {
                                    var storedName = storedNameMatch.Groups[1].Value;
                                    if (storedName != currentName)
                                        n.Message = n.Message.Replace($"\"{storedName}\"", $"\"{currentName}\"");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[NotificationService] Could not enrich image for doc {docId}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NotificationService] Image enrichment failed, returning notifications without images: {ex.Message}");
            }

            return notifications;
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
