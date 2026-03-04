using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WarrancyApplication.Models;

namespace WarrancyApplication.Services;

public class NotificationApiClient : BaseApiClient
{
    public NotificationApiClient() : base()
    {
    }

    public async Task<List<AppNotification>> GetUserNotificationsAsync(Guid userId, int skip = 0, int take = 50)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting notifications for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/notifications/user/{userId}?skip={skip}&take={take}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var notifications = JsonSerializer.Deserialize<List<AppNotification>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {notifications?.Count} notifications");
                return notifications ?? new List<AppNotification>();
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                await HandleUnauthorizedAsync();
                return new List<AppNotification>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting notifications: {response.StatusCode}");
                return new List<AppNotification>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetUserNotificationsAsync: {ex.Message}");
            return new List<AppNotification>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetUserNotificationsAsync: {ex.Message}");
            return new List<AppNotification>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserNotificationsAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<AppNotification>();
        }
    }

    public async Task<int> GetUnreadCountAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting unread count for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/notifications/user/{userId}/unread-count");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(responseContent);
                var count = doc.RootElement.GetProperty("count").GetInt32();
                Debug.WriteLine($"[Frontend] Unread count: {count}");
                return count;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorizedAsync();
                return 0;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting unread count: {response.StatusCode}");
                return 0;
            }
        }
        catch (TaskCanceledException)
        {
            return 0;
        }
        catch (OperationCanceledException)
        {
            return 0;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUnreadCountAsync: {ex.Message}");
            return 0;
        }
    }

    public async Task<bool> MarkAsReadAsync(Guid notificationId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Marking notification as read: {notificationId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.PutAsync($"api/notifications/{notificationId}/read", null);
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            return response.IsSuccessStatusCode;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in MarkAsReadAsync: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> MarkAllAsReadAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Marking all notifications as read for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.PutAsync($"api/notifications/user/{userId}/read-all", null);
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            return response.IsSuccessStatusCode;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in MarkAllAsReadAsync: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> DeleteNotificationAsync(Guid notificationId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting notification: {notificationId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/notifications/{notificationId}");
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            return response.IsSuccessStatusCode;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteNotificationAsync: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> ClearAllNotificationsAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Clearing all notifications for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/notifications/user/{userId}/clear");
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            return response.IsSuccessStatusCode;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in ClearAllNotificationsAsync: {ex.Message}");
            return false;
        }
    }

    public async Task<List<NotificationPreference>> GetPreferencesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting notification preferences for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/notifications/preferences/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var preferences = JsonSerializer.Deserialize<List<NotificationPreference>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {preferences?.Count} preferences");
                return preferences ?? new List<NotificationPreference>();
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorizedAsync();
                return new List<NotificationPreference>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting preferences: {response.StatusCode}");
                return new List<NotificationPreference>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetPreferencesAsync: {ex.Message}");
            return new List<NotificationPreference>();
        }
    }

    public async Task<bool> SavePreferencesAsync(Guid userId, List<NotificationPreference> preferences)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Saving notification preferences for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.PutAsJsonAsync($"api/notifications/preferences/{userId}", preferences, _jsonOptions);
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in SavePreferencesAsync: {ex.Message}");
            return false;
        }
    }
}
