using System.Diagnostics;
using Microsoft.Identity.Client;

namespace WarrancyApplication.Services;

public class AuthenticationService
{
    private const string AuthTokenKey = "auth_token";
    private const string UserIdKey = "user_id";
    private const string UserNameKey = "user_name";
    private const string UserEmailKey = "user_email";
    private const string AuthProviderKey = "auth_provider";
    private const string IsAuthenticatedKey = "is_authenticated";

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
    /// Gets the authentication token for API calls
    /// </summary>
    public async Task<string?> GetAuthTokenAsync()
    {
        try
        {
            return await SecureStorage.GetAsync(AuthTokenKey);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AuthService] Error getting auth token: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Attempts to refresh the access token via MSAL silent auth.
    /// Concurrent callers are coalesced � only one MSAL network call runs at a time;
    /// subsequent callers await the same in-flight result.
    /// Returns true if a new token was obtained and stored.
    /// Returns false if UI is required (expired session, revoked consent, etc.).
    /// </summary>
    public async Task<bool> TryRefreshAccessTokenSilentlyAsync(bool forceServerRefresh = false)
    {
        // Fast path: if we already hold a fresh token and no forced refresh, skip.
        if (!forceServerRefresh)
        {
            var tokenAge = DateTime.UtcNow - LastTokenSaveTimeUtc;
            if (tokenAge.TotalMinutes <= 4)
            {
                Debug.WriteLine($"[AuthService] Skipping silent refresh — token is only {tokenAge.TotalSeconds:F0}s old");
                return true;
            }
        }

        // Coalesce concurrent callers behind a single network call.
        await _refreshGate.WaitAsync();
        try
        {
            // Re-check after acquiring the lock — another thread may have just refreshed.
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
            Debug.WriteLine("[AuthService] Silent token refresh successful; token saved");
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
