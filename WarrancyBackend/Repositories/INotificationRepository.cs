using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WarrancyBackend.Notification;

namespace WarrancyBackend.Repositories
{
    public interface INotificationRepository
    {
        Task<Notification.Notification?> GetByIdAsync(Guid id);
        Task<IEnumerable<Notification.Notification>> GetByUserIdAsync(Guid userId, int skip = 0, int take = 50);
        Task<int> GetUnreadCountAsync(Guid userId);
        Task AddAsync(Notification.Notification notification);
        Task AddRangeAsync(IEnumerable<Notification.Notification> notifications);
        Task MarkAsReadAsync(Guid id);
        Task MarkAllAsReadAsync(Guid userId);
        Task DeleteAsync(Guid id);
        Task DeleteAllByUserAsync(Guid userId);
        Task<bool> ExistsAsync(Guid userId, Guid? relatedDocumentId, NotificationType type, int reminderDays);
        Task BackfillDocumentImageUrlAsync(Guid relatedDocumentId, string? imageUrl);
        Task UpdateDocumentNameInNotificationsAsync(Guid documentId, string oldName, string newName);

        Task<IEnumerable<NotificationPreference>> GetPreferencesAsync(Guid userId);
        Task SavePreferencesAsync(Guid userId, IEnumerable<NotificationPreference> preferences);
    }
}
