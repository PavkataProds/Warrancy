using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WarrancyBackend.Notification;
using WarrancyBackend.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;

namespace WarrancyBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserNotifications(Guid userId, [FromQuery] int skip = 0, [FromQuery] int take = 50)
        {
            Debug.WriteLine($"[Backend] GET /api/notifications/user/{userId}?skip={skip}&take={take}");
            try
            {
                var notifications = await _notificationService.GetUserNotificationsAsync(userId, skip, take);
                var list = notifications.ToList();
                Debug.WriteLine($"[Backend] Found {list.Count} notifications for user: {userId}");
                return Ok(list);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error fetching notifications for user {userId}: {ex.Message}");
                return Ok(new List<object>());
            }
        }

        [HttpGet("user/{userId}/unread-count")]
        public async Task<IActionResult> GetUnreadCount(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/notifications/user/{userId}/unread-count");
            var count = await _notificationService.GetUnreadCountAsync(userId);
            Debug.WriteLine($"[Backend] Unread count for user {userId}: {count}");
            return Ok(new { count });
        }

        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(Guid id)
        {
            Debug.WriteLine($"[Backend] PUT /api/notifications/{id}/read");
            var notification = await _notificationService.GetNotificationAsync(id);
            if (notification == null)
            {
                return NotFound();
            }
            await _notificationService.MarkAsReadAsync(id);
            return NoContent();
        }

        [HttpPut("user/{userId}/read-all")]
        public async Task<IActionResult> MarkAllAsRead(Guid userId)
        {
            Debug.WriteLine($"[Backend] PUT /api/notifications/user/{userId}/read-all");
            await _notificationService.MarkAllAsReadAsync(userId);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteNotification(Guid id)
        {
            Debug.WriteLine($"[Backend] DELETE /api/notifications/{id}");
            var notification = await _notificationService.GetNotificationAsync(id);
            if (notification == null)
            {
                return NotFound();
            }
            await _notificationService.DeleteNotificationAsync(id);
            return NoContent();
        }

        [HttpDelete("user/{userId}/clear")]
        public async Task<IActionResult> ClearAll(Guid userId)
        {
            Debug.WriteLine($"[Backend] DELETE /api/notifications/user/{userId}/clear");
            await _notificationService.DeleteAllByUserAsync(userId);
            return NoContent();
        }

        [HttpGet("preferences/{userId}")]
        public async Task<IActionResult> GetPreferences(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/notifications/preferences/{userId}");
            var preferences = await _notificationService.GetPreferencesAsync(userId);
            return Ok(preferences);
        }

        [HttpPut("preferences/{userId}")]
        public async Task<IActionResult> SavePreferences(Guid userId, [FromBody] List<NotificationPreference> preferences)
        {
            Debug.WriteLine($"[Backend] PUT /api/notifications/preferences/{userId}");
            await _notificationService.SavePreferencesAsync(userId, preferences);
            return NoContent();
        }
    }
}
