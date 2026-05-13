using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WarrancyBackend.Data;
using WarrancyBackend.Notification;

namespace WarrancyBackend.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly WarrancyDbContext _context;

        public NotificationRepository(WarrancyDbContext context)
        {
            _context = context;
        }

        public async Task<Notification.Notification?> GetByIdAsync(Guid id)
        {
            return await _context.Notifications.FindAsync(id);
        }

        public async Task<IEnumerable<Notification.Notification>> GetByUserIdAsync(Guid userId, int skip = 0, int take = 50)
        {
            return await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Skip(skip)
                .Take(take)
                .ToListAsync();
        }

        public async Task<int> GetUnreadCountAsync(Guid userId)
        {
            return await _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        public async Task AddAsync(Notification.Notification notification)
        {
            await _context.Notifications.AddAsync(notification);
            await _context.SaveChangesAsync();
        }

        public async Task AddRangeAsync(IEnumerable<Notification.Notification> notifications)
        {
            await _context.Notifications.AddRangeAsync(notifications);
            await _context.SaveChangesAsync();
        }

        public async Task MarkAsReadAsync(Guid id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification != null)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAllAsReadAsync(Guid userId)
        {
            var unread = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            var now = DateTime.UtcNow;
            foreach (var notification in unread)
            {
                notification.IsRead = true;
                notification.ReadAt = now;
            }

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification != null)
            {
                _context.Notifications.Remove(notification);
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteAllByUserAsync(Guid userId)
        {
            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .ToListAsync();

            _context.Notifications.RemoveRange(notifications);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(Guid userId, Guid? relatedDocumentId, NotificationType type, int reminderDays)
        {
            // For expired notifications (days=0), check if ANY notification of this type/document
            // already exists — no time window, no message filter.
            // This prevents re-notifying every scheduler cycle once expired.
            if (reminderDays == 0)
            {
                return await _context.Notifications.AnyAsync(n =>
                    n.UserId == userId &&
                    n.RelatedDocumentId == relatedDocumentId &&
                    n.Type == type);
            }

            // For upcoming reminders, check within a 24-hour window to avoid same-day duplicates.
            var cutoff = DateTime.UtcNow.AddHours(-24);

            return await _context.Notifications.AnyAsync(n =>
                n.UserId == userId &&
                n.RelatedDocumentId == relatedDocumentId &&
                n.Type == type &&
                n.CreatedAt > cutoff &&
                n.Message.Contains($"{reminderDays} day"));
        }

        public Task BackfillDocumentImageUrlAsync(Guid relatedDocumentId, string? imageUrl)
        {
            // DocumentImageUrl is [NotMapped] — enriched live in NotificationService.
            // Backfill is a no-op; kept in the interface for compatibility.
            return Task.CompletedTask;
        }

        public async Task UpdateDocumentNameInNotificationsAsync(Guid documentId, string oldName, string newName)
        {
            if (string.IsNullOrEmpty(oldName) || oldName == newName) return;

            var notifications = await _context.Notifications
                .Where(n => n.RelatedDocumentId == documentId)
                .ToListAsync();

            var oldQuoted = $"\"{oldName}\"";
            var newQuoted = $"\"{newName}\"";

            foreach (var n in notifications)
            {
                if (n.Message.Contains(oldQuoted))
                    n.Message = n.Message.Replace(oldQuoted, newQuoted);
            }

            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<NotificationPreference>> GetPreferencesAsync(Guid userId)
        {
            return await _context.NotificationPreferences
                .Where(p => p.UserId == userId)
                .ToListAsync();
        }

        public async Task SavePreferencesAsync(Guid userId, IEnumerable<NotificationPreference> preferences)
        {
            // Remove existing preferences for this user
            var existing = await _context.NotificationPreferences
                .Where(p => p.UserId == userId)
                .ToListAsync();
            _context.NotificationPreferences.RemoveRange(existing);

            // Add new preferences
            foreach (var pref in preferences)
            {
                pref.UserId = userId;
            }
            await _context.NotificationPreferences.AddRangeAsync(preferences);
            await _context.SaveChangesAsync();
        }
    }
}
