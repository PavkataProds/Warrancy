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
            // Check if a notification for this document/type/reminder window already exists
            // within the last 24 hours to avoid duplicates
            var cutoff = DateTime.UtcNow.AddHours(-24);

            return await _context.Notifications.AnyAsync(n =>
                n.UserId == userId &&
                n.RelatedDocumentId == relatedDocumentId &&
                n.Type == type &&
                n.CreatedAt > cutoff &&
                n.Message.Contains($"{reminderDays} day"));
        }

        public async Task BackfillDocumentImageUrlAsync(Guid relatedDocumentId, string? imageUrl)
        {
            var toUpdate = await _context.Notifications
                .Where(n => n.RelatedDocumentId == relatedDocumentId && n.DocumentImageUrl == null)
                .ToListAsync();

            if (toUpdate.Count == 0) return;

            foreach (var n in toUpdate)
                n.DocumentImageUrl = imageUrl;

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
