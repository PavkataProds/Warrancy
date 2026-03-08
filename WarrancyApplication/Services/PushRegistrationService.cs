using System.Diagnostics;
using System.Net.Http.Json;

namespace WarrancyApplication.Services;

/// <summary>
/// Cross-platform service that registers / unregisters the device push token
/// with the Warrancy backend so Azure Notification Hub can target this device.
/// </summary>
public class PushRegistrationService : BaseApiClient
{
    private const string PushTokenKey = "push_token";
    private const string PushPlatformKey = "push_platform";

    public static PushRegistrationService Instance { get; } = new();

    private PushRegistrationService() : base() { }

    /// <summary>
    /// Stores the platform push token locally and registers it with the backend.
    /// Called from platform-specific code when a push token is received.
    /// </summary>
    public async Task RegisterTokenAsync(string platform, string pushToken)
    {
        try
        {
            Debug.WriteLine($"[PushRegistration] Storing token for {platform}: {pushToken[..Math.Min(20, pushToken.Length)]}...");

            await SecureStorage.SetAsync(PushTokenKey, pushToken);
            await SecureStorage.SetAsync(PushPlatformKey, platform);

            // If the user is already logged in, register immediately
            if (await _authService.IsAuthenticatedAsync())
            {
                await RegisterWithBackendAsync();
            }
            else
            {
                Debug.WriteLine("[PushRegistration] User not authenticated yet — token stored for later registration.");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PushRegistration] Error storing push token: {ex.Message}");
        }
    }

    /// <summary>
    /// Sends the stored push token to the backend. Called after login.
    /// </summary>
    public async Task RegisterWithBackendAsync()
    {
        try
        {
            var pushToken = await SecureStorage.GetAsync(PushTokenKey);
            var platform = await SecureStorage.GetAsync(PushPlatformKey);
            var userId = await _authService.GetUserIdAsync();

            if (string.IsNullOrEmpty(pushToken) || string.IsNullOrEmpty(platform) || !userId.HasValue)
            {
                Debug.WriteLine("[PushRegistration] Missing token, platform, or userId — skipping backend registration.");
                return;
            }

            await EnsureAuthenticatedAsync();

            var payload = new { userId = userId.Value, platform, pushToken };
            var response = await _client.PostAsJsonAsync("api/push/register", payload, _jsonOptions);

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[PushRegistration] Device registered with backend for user {userId.Value} on {platform}.");
            }
            else
            {
                var body = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"[PushRegistration] Backend registration failed ({response.StatusCode}): {body}");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PushRegistration] Error registering with backend: {ex.Message}");
        }
    }

    /// <summary>
    /// Unregisters the device from push notifications. Called on logout.
    /// </summary>
    public async Task UnregisterAsync()
    {
        try
        {
            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                Debug.WriteLine("[PushRegistration] No userId — skipping unregister.");
                return;
            }

            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/push/unregister?userId={userId.Value}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[PushRegistration] Device unregistered for user {userId.Value}.");
            }
            else
            {
                Debug.WriteLine($"[PushRegistration] Unregister failed: {response.StatusCode}");
            }

            SecureStorage.Remove(PushTokenKey);
            SecureStorage.Remove(PushPlatformKey);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PushRegistration] Error unregistering: {ex.Message}");
        }
    }
}
