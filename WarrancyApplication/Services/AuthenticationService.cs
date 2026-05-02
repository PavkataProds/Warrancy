using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Identity.Client;

namespace WarrancyApplication.Services;

public class AuthenticationService
{
    private const string AuthTokenKey = "auth_token";         // Entra token (kept for initial login exchange)
    private const string UserIdKey = "user_id";
    private const string UserNameKey = "user_name";
    private const string UserEmailKey = "user_email";
    private const string AuthProviderKey = "auth_provider";
    private const string IsAuthenticatedKey = "is_authenticated";
    private const string BackendAccessTokenKey = "backend_access_token";
    private const string BackendRefreshTokenKey = "backend_refresh_token";
    private const string BackendTokenExpiresAtKey = "backend_token_expires_at";

    public static AuthenticationService Instance { get; } = new AuthenticationService();

    public event EventHandler? AuthRequired;

    /// <summary>
    /// Timestamp of when the access token was last saved.
    /// Used to skip redundant silent token refreshes right after login.
    /// </summary>
    public DateTime LastTokenSaveTimeUtc { get; private set; } = DateTime.MinValue;

    // Gate to ensure only one MSAL silent refresh runs at a time.
    // Concurrent callers await the same in-flight task instead of
    // each firing a separate network round-trip.
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private Task<bool>? _inflightRefresh;

    private AuthenticationService() { }

    public void NotifyAuthRequired()
    {
        try
        {
            AuthRequired?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error notifying AuthRequired: {ex.Message}");
        }
    }

    /// <summary>
    /// Checks if the user is currently authenticated
    /// </summary>
    public async Task<bool> IsAuthenticatedAsync()
    {
        try
        {
            var isAuth = await SecureStorage.GetAsync(IsAuthenticatedKey);
            var userId = await SecureStorage.GetAsync(UserIdKey);
            
            bool authenticated = isAuth == "true" && !string.IsNullOrEmpty(userId);
            Debug.WriteLine($"[AuthService] IsAuthenticated: {authenticated}");
            return authenticated;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error checking authentication: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Gets the current user ID
    /// </summary>
    public async Task<Guid?> GetUserIdAsync()
    {
        try
        {
            var userIdString = await SecureStorage.GetAsync(UserIdKey);
            if (Guid.TryParse(userIdString, out var userId))
            {
                return userId;
            }
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error getting user ID: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Gets the current user's name
    /// </summary>
    public async Task<string?> GetUserNameAsync()
    {
        try
        {
            return await SecureStorage.GetAsync(UserNameKey);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error getting user name: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Gets the current user's email
    /// </summary>
    public async Task<string?> GetUserEmailAsync()
    {
        try
        {
            return await SecureStorage.GetAsync(UserEmailKey);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error getting user email: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Gets the authentication provider (Google, Facebook, etc.)
    /// </summary>
    public async Task<string?> GetAuthProviderAsync()
    {
        try
        {
            return await SecureStorage.GetAsync(AuthProviderKey);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error getting auth provider: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Saves authentication data after successful login
    /// </summary>
    public async Task SaveAuthenticationAsync(string token, Guid userId, string userName, string userEmail, string provider)
    {
        try
        {
            Debug.WriteLine($"[AuthService] Attempting to save authentication for user: {userName} ({provider})");
            
            await SecureStorage.SetAsync(AuthTokenKey, token);
            await SecureStorage.SetAsync(UserIdKey, userId.ToString());
            await SecureStorage.SetAsync(UserNameKey, userName);
            await SecureStorage.SetAsync(UserEmailKey, userEmail);
            await SecureStorage.SetAsync(AuthProviderKey, provider);
            await SecureStorage.SetAsync(IsAuthenticatedKey, "true");
            
            LastTokenSaveTimeUtc = DateTime.UtcNow;
            
            Debug.WriteLine($"[AuthService] Authentication saved successfully for user: {userName} ({provider})");

            // Register any stored push token with the backend for this user
            _ = Task.Run(async () =>
            {
                try { await PushRegistrationService.Instance.RegisterWithBackendAsync(); }
                catch (Exception pushEx) { Debug.WriteLine($"[AuthService] Push registration after login failed: {pushEx.Message}"); }
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error saving authentication: {ex.Message}");
            Debug.WriteLine($"[AuthService] Full exception: {ex}");
            
            // Check if this is a keychain-related error
            if (ex.Message.Contains("keychain", StringComparison.OrdinalIgnoreCase) || 
                ex.Message.Contains("entitlements", StringComparison.OrdinalIgnoreCase))
            {
                Debug.WriteLine("[AuthService] Detected keychain error in SecureStorage - this may be an entitlements issue");
            }
            
            throw;
        }
    }

    /// <summary>
    /// Clears all authentication data (logout)
    /// This clears SecureStorage only - for full MSAL logout, use SignOutAsync
    /// </summary>
    public async Task ClearAuthenticationAsync()
    {
        try
        {
            SecureStorage.Remove(AuthTokenKey);
            SecureStorage.Remove(UserIdKey);
            SecureStorage.Remove(UserNameKey);
            SecureStorage.Remove(UserEmailKey);
            SecureStorage.Remove(AuthProviderKey);
            SecureStorage.Remove(IsAuthenticatedKey);
            SecureStorage.Remove(BackendAccessTokenKey);
            SecureStorage.Remove(BackendRefreshTokenKey);
            SecureStorage.Remove(BackendTokenExpiresAtKey);
            
            Debug.WriteLine("[AuthService] Authentication cleared");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error clearing authentication: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Complete sign out - clears both SecureStorage AND MSAL token cache
    /// This forces the user to sign in again and allows account switching
    /// </summary>
    public async Task SignOutAsync()
    {
        try
        {
            Debug.WriteLine("[AuthService] Starting complete sign out...");

            // Unregister this device from push notifications before clearing credentials
            try { await PushRegistrationService.Instance.UnregisterAsync(); }
            catch (Exception pushEx) { Debug.WriteLine($"[AuthService] Push unregister on sign-out failed: {pushEx.Message}"); }

            // Revoke backend refresh tokens on the server
            try
            {
                var backendToken = await SecureStorage.GetAsync(BackendAccessTokenKey);
                if (!string.IsNullOrEmpty(backendToken))
                {
                    using var http = CreateAuthHttpClient();
                    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", backendToken);
                    await http.PostAsync("/api/auth/revoke", null);
                }
            }
            catch (Exception revokeEx) { Debug.WriteLine($"[AuthService] Backend token revoke on sign-out failed: {revokeEx.Message}"); }

            // Clear SecureStorage
            await ClearAuthenticationAsync();

            // Clear MSAL token cache (allows account switching)
            var accounts = await EntraConfig.PublicClientApp.GetAccountsAsync();
            Debug.WriteLine($"[AuthService] Found {accounts.Count()} MSAL accounts to remove");

            foreach (var account in accounts)
            {
                await EntraConfig.PublicClientApp.RemoveAsync(account);
                Debug.WriteLine($"[AuthService] Removed MSAL account: {account.Username}");
            }

            Debug.WriteLine("[AuthService] Complete sign out successful");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error during sign out: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Gets the authentication token for API calls.
    /// Returns the backend-issued JWT if available, otherwise falls back to the Entra token.
    /// </summary>
    public async Task<string?> GetAuthTokenAsync()
    {
        try
        {
            // Prefer backend token (long-lived)
            var backendToken = await SecureStorage.GetAsync(BackendAccessTokenKey);
            if (!string.IsNullOrEmpty(backendToken))
                return backendToken;

            // Fall back to Entra token (used briefly during login before exchange)
            return await SecureStorage.GetAsync(AuthTokenKey);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error getting auth token: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Exchanges the current Entra access token for backend-issued long-lived tokens.
    /// Called once after successful MSAL interactive login.
    /// </summary>
    public async Task<bool> ExchangeEntraTokenForBackendTokensAsync()
    {
        try
        {
            var entraToken = await SecureStorage.GetAsync(AuthTokenKey);
            if (string.IsNullOrEmpty(entraToken))
            {
                Debug.WriteLine("[AuthService] No Entra token available for exchange");
                return false;
            }

            using var http = CreateAuthHttpClient();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", entraToken);

            var deviceInfo = $"{DeviceInfo.Platform} {DeviceInfo.Model} ({DeviceInfo.Name})";
            var payload = JsonSerializer.Serialize(new { deviceInfo });
            var content = new StringContent(payload, Encoding.UTF8, "application/json");

            var response = await http.PostAsync("/api/auth/exchange", content);

            if (!response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[AuthService] Token exchange failed: {response.StatusCode}");
                return false;
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var accessToken = root.GetProperty("accessToken").GetString()!;
            var refreshToken = root.GetProperty("refreshToken").GetString()!;
            var expiresAt = root.GetProperty("expiresAt").GetDateTime();

            await SecureStorage.SetAsync(BackendAccessTokenKey, accessToken);
            await SecureStorage.SetAsync(BackendRefreshTokenKey, refreshToken);
            await SecureStorage.SetAsync(BackendTokenExpiresAtKey, expiresAt.ToString("O"));

            LastTokenSaveTimeUtc = DateTime.UtcNow;

            Debug.WriteLine($"[AuthService] Backend token exchange successful, expires {expiresAt:u}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Token exchange error: {ex.Message}");
            return false;
        }
    }

    // ── Apple Sign In ─────────────────────────────────────────────────────

    /// <summary>
    /// Result returned by <see cref="ExchangeAppleTokenAsync"/>.
    /// </summary>
    public record AppleExchangeResult(bool Success, Guid UserId, string Email, string Name, string? Error = null);

    /// <summary>
    /// Exchanges a native Apple identity token for backend-issued long-lived tokens.
    /// Called once after ASAuthorizationAppleIDProvider delivers a credential.
    /// Stores all auth data (backend tokens + user info) in SecureStorage.
    /// </summary>
    public async Task<AppleExchangeResult> ExchangeAppleTokenAsync(
        string identityToken,
        string? credentialEmail,
        string? credentialName,
        string deviceInfo)
    {
        try
        {
            using var http = CreateAuthHttpClient();

            var payload = JsonSerializer.Serialize(new
            {
                identityToken,
                email      = credentialEmail,
                name       = credentialName,
                deviceInfo
            });
            var content = new StringContent(payload, Encoding.UTF8, "application/json");

            var response = await http.PostAsync("/api/auth/exchange-apple", content);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"[AuthService] Apple token exchange failed: {response.StatusCode} — {errorBody}");
                return new AppleExchangeResult(false, Guid.Empty, "", "", $"{(int)response.StatusCode} {response.StatusCode}: {errorBody}");
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var accessToken  = root.GetProperty("accessToken").GetString()!;
            var refreshToken = root.GetProperty("refreshToken").GetString()!;
            var expiresAt    = root.GetProperty("expiresAt").GetDateTime();
            var userId       = Guid.Parse(root.GetProperty("userId").GetString()!);
            var email        = root.GetProperty("email").GetString() ?? "";
            var name         = root.GetProperty("name").GetString()  ?? "User";

            // Persist backend tokens + user identity
            await SecureStorage.SetAsync(BackendAccessTokenKey,    accessToken);
            await SecureStorage.SetAsync(BackendRefreshTokenKey,   refreshToken);
            await SecureStorage.SetAsync(BackendTokenExpiresAtKey, expiresAt.ToString("O"));
            await SecureStorage.SetAsync(UserIdKey,                userId.ToString());
            await SecureStorage.SetAsync(UserEmailKey,             email);
            await SecureStorage.SetAsync(UserNameKey,              name);
            await SecureStorage.SetAsync(AuthProviderKey,          "Apple");
            await SecureStorage.SetAsync(IsAuthenticatedKey,       "true");

            LastTokenSaveTimeUtc = DateTime.UtcNow;

            Debug.WriteLine($"[AuthService] Apple token exchange successful: {name} ({email}), userId={userId}");
            return new AppleExchangeResult(true, userId, email, name);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Apple token exchange error: {ex.Message}\n{ex}");
            return new AppleExchangeResult(false, Guid.Empty, "", "", ex.Message);
        }
    }

    /// <summary>
    /// Updates only the stored display name (e.g. after DB lookup returns a better value).
    /// </summary>
    public async Task UpdateStoredNameAsync(string name)
    {
        try
        {
            await SecureStorage.SetAsync(UserNameKey, name);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error updating stored name: {ex.Message}");
        }
    }

    /// <summary>
    /// Refreshes backend tokens using the stored refresh token.
    /// This is the primary token refresh mechanism — no Entra/MSAL involved.
    /// </summary>
    public async Task<bool> RefreshBackendTokenAsync()
    {
        try
        {
            var refreshToken = await SecureStorage.GetAsync(BackendRefreshTokenKey);
            if (string.IsNullOrEmpty(refreshToken))
            {
                Debug.WriteLine("[AuthService] No backend refresh token available");
                return false;
            }

            using var http = CreateAuthHttpClient();

            var deviceInfo = $"{DeviceInfo.Platform} {DeviceInfo.Model} ({DeviceInfo.Name})";
            var payload = JsonSerializer.Serialize(new { refreshToken, deviceInfo });
            var content = new StringContent(payload, Encoding.UTF8, "application/json");

            var response = await http.PostAsync("/api/auth/refresh", content);

            if (!response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[AuthService] Backend token refresh failed: {response.StatusCode}");
                return false;
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var accessToken = root.GetProperty("accessToken").GetString()!;
            var newRefreshToken = root.GetProperty("refreshToken").GetString()!;
            var expiresAt = root.GetProperty("expiresAt").GetDateTime();

            await SecureStorage.SetAsync(BackendAccessTokenKey, accessToken);
            await SecureStorage.SetAsync(BackendRefreshTokenKey, newRefreshToken);
            await SecureStorage.SetAsync(BackendTokenExpiresAtKey, expiresAt.ToString("O"));

            LastTokenSaveTimeUtc = DateTime.UtcNow;

            Debug.WriteLine($"[AuthService] Backend token refreshed, expires {expiresAt:u}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Backend token refresh error: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Checks whether we hold backend tokens (as opposed to only Entra tokens).
    /// </summary>
    public async Task<bool> HasBackendTokensAsync()
    {
        try
        {
            var rt = await SecureStorage.GetAsync(BackendRefreshTokenKey);
            return !string.IsNullOrEmpty(rt);
        }
        catch { return false; }
    }

    /// <summary>
    /// Creates an HttpClient pointing at the backend API base URL.
    /// Mirrors the base URL logic from BaseApiClient.
    /// </summary>
    private static HttpClient CreateAuthHttpClient()
    {
        var handler = new HttpClientHandler();
#if DEBUG
        handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
#endif

        string baseUrl;
#if DEBUG
    #if ANDROID
        baseUrl = "https://10.0.2.2:7292";
    #elif IOS || MACCATALYST
        baseUrl = "https://api.warrancy.com";
    #else
        baseUrl = "https://localhost:7292";
    #endif
#else
        baseUrl = "https://api.warrancy.com";
#endif

        var client = new HttpClient(handler) { BaseAddress = new Uri(baseUrl) };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        client.Timeout = TimeSpan.FromSeconds(30);
        return client;
    }

    /// <summary>
    /// Attempts to refresh the access token.
    /// Primary path: uses backend refresh token (365-day lifetime).
    /// Fallback: if no backend tokens exist yet, uses MSAL silent auth (for migration).
    /// Returns true if a valid token is available, false if re-login is required.
    /// </summary>
    public async Task<bool> TryRefreshAccessTokenSilentlyAsync(bool forceServerRefresh = false)
    {
        // Fast path: if we have a fresh backend token, skip.
        if (!forceServerRefresh)
        {
            var tokenAge = DateTime.UtcNow - LastTokenSaveTimeUtc;
            if (tokenAge.TotalMinutes <= 4)
            {
                Debug.WriteLine($"[AuthService] Skipping refresh — token is only {tokenAge.TotalSeconds:F0}s old");
                return true;
            }
        }

        // Coalesce concurrent callers behind a single network call.
        await _refreshGate.WaitAsync();
        try
        {
            // Re-check after acquiring the lock.
            if (!forceServerRefresh)
            {
                var tokenAge = DateTime.UtcNow - LastTokenSaveTimeUtc;
                if (tokenAge.TotalMinutes <= 4)
                {
                    Debug.WriteLine($"[AuthService] Token was refreshed by another caller ({tokenAge.TotalSeconds:F0}s ago)");
                    return true;
                }
            }

            _inflightRefresh = RefreshTokenCoreAsync(forceServerRefresh);
            return await _inflightRefresh;
        }
        finally
        {
            _inflightRefresh = null;
            _refreshGate.Release();
        }
    }

    private async Task<bool> RefreshTokenCoreAsync(bool forceServerRefresh = false)
    {
        // ── Primary path: backend refresh tokens (365-day lifetime) ──
        if (await HasBackendTokensAsync())
        {
            Debug.WriteLine("[AuthService] Refreshing via backend refresh token...");

            // Check if access token is still valid (not expired)
            if (!forceServerRefresh)
            {
                try
                {
                    var expiresAtStr = await SecureStorage.GetAsync(BackendTokenExpiresAtKey);
                    if (DateTime.TryParse(expiresAtStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expiresAt)
                        && expiresAt > DateTime.UtcNow.AddMinutes(5))
                    {
                        Debug.WriteLine($"[AuthService] Backend access token still valid until {expiresAt:u}");
                        LastTokenSaveTimeUtc = DateTime.UtcNow;
                        return true;
                    }
                }
                catch { /* continue to refresh */ }
            }

            if (await RefreshBackendTokenAsync())
                return true;

            Debug.WriteLine("[AuthService] Backend refresh failed — session expired");
            return false;
        }

        // ── Fallback: MSAL silent auth (for users who haven't migrated yet) ──
        Debug.WriteLine("[AuthService] No backend tokens — trying MSAL silent refresh...");
        return await RefreshViaMsalAsync(forceServerRefresh);
    }

    /// <summary>
    /// Legacy MSAL-based silent token refresh. Used only as a migration fallback
    /// for users who were already logged in before the backend token system.
    /// After a successful MSAL refresh, we attempt to exchange for backend tokens.
    /// </summary>
    private async Task<bool> RefreshViaMsalAsync(bool forceServerRefresh)
    {
        try
        {
            var publicClientApp = EntraConfig.PublicClientApp;
            var accounts = await publicClientApp.GetAccountsAsync();
            var account = accounts.FirstOrDefault();

            if (account == null)
            {
                Debug.WriteLine("[AuthService] No MSAL account available for silent refresh");
                return false;
            }

            Debug.WriteLine($"[AuthService] Attempting silent token refresh (account: {account.Username})...");

            // Force a server round-trip (using the refresh token) when:
            //  - The caller explicitly requests it (e.g. app resume keep-alive), OR
            //  - The cached access token is likely expired (> 50 min old).
            // This ensures the server-side CIAM session stays alive and issues a
            // new refresh token, resetting its sliding-window inactivity timer.
            var tokenAge = DateTime.UtcNow - LastTokenSaveTimeUtc;
            bool forceRefresh = forceServerRefresh || tokenAge.TotalMinutes > 50;

            var result = await publicClientApp
                .AcquireTokenSilent(EntraConfig.Scopes, account)
                .WithForceRefresh(forceRefresh)
                .ExecuteAsync();

            if (result == null || string.IsNullOrEmpty(result.AccessToken))
            {
                Debug.WriteLine("[AuthService] Silent token refresh returned no access token");
                return false;
            }

            Debug.WriteLine($"[AuthService] Token refreshed — expires: {result.ExpiresOn:u}, " +
                            $"forceRefresh={forceRefresh}, scopes=[{string.Join(", ", result.Scopes)}]");

            var userId = await GetUserIdAsync();
            var userName = await GetUserNameAsync();
            var userEmail = await GetUserEmailAsync();
            var provider = await GetAuthProviderAsync();

            if (!userId.HasValue || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(userEmail) || string.IsNullOrEmpty(provider))
            {
                Debug.WriteLine("[AuthService] Missing local auth profile data; cannot persist refreshed token safely");
                return false;
            }

            await SaveAuthenticationAsync(result.AccessToken, userId.Value, userName, userEmail, provider);
            Debug.WriteLine("[AuthService] MSAL silent refresh successful; attempting backend token exchange...");

            // Automatically migrate to backend tokens
            await ExchangeEntraTokenForBackendTokensAsync();

            return true;
        }
        catch (MsalUiRequiredException ex)
        {
            Debug.WriteLine($"[AuthService] Silent token refresh requires UI: {ex.ErrorCode} - {ex.Message}");
            Debug.WriteLine($"[AuthService] Classification: {ex.Classification}, StatusCode: {ex.StatusCode}");
            if (ex.Message.Contains("AADSTS700084", StringComparison.OrdinalIgnoreCase))
                Debug.WriteLine("[AuthService] >>> REFRESH TOKEN EXPIRED — CIAM token lifetime policy is too short (default 24h)");
            else if (ex.Message.Contains("AADSTS50133", StringComparison.OrdinalIgnoreCase))
                Debug.WriteLine("[AuthService] >>> SESSION EXPIRED — Conditional Access sign-in frequency may not be applied");
            else if (ex.Message.Contains("AADSTS50076", StringComparison.OrdinalIgnoreCase) ||
                     ex.Message.Contains("AADSTS50079", StringComparison.OrdinalIgnoreCase))
                Debug.WriteLine("[AuthService] >>> MFA/CLAIMS CHALLENGE required");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error refreshing token silently: {ex.GetType().Name} - {ex.Message}");
            return false;
        }
    }
}
