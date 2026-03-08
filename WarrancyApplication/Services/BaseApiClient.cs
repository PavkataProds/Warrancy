using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;

namespace WarrancyApplication.Services;

/// <summary>
/// Base API client with authentication support
/// </summary>
public abstract class BaseApiClient
{
    protected readonly HttpClient _client;
    protected readonly AuthenticationService _authService;
    protected readonly JsonSerializerOptions _jsonOptions;

    private static int _authRequiredNotified;

#if DEBUG
    #if ANDROID
        protected readonly string _baseUrl = "https://10.0.2.2:7292"; // Android Emulator special IP for local development
    #elif WINDOWS
        protected readonly string _baseUrl = "https://localhost:7292"; // Windows local development
    #elif IOS || MACCATALYST
        protected readonly string _baseUrl = "https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net"; // Mac: always use Azure
    #else
        protected readonly string _baseUrl = "https://localhost:7292"; // Default for other platforms
    #endif
#else
    protected readonly string _baseUrl = "https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net"; // Azure production URL
#endif

    protected BaseApiClient()
    {
        var handler = new HttpClientHandler();
        
#if DEBUG
        // For development - ignore SSL certificate errors for local testing
        handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
#else
        // For production - use default validation (Azure certificates should be valid)
#endif
        
        _client = new HttpClient(handler);
        _client.BaseAddress = new Uri(_baseUrl);
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _client.Timeout = TimeSpan.FromSeconds(30);
        
        _authService = AuthenticationService.Instance;
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver(),
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } // Serialize enums as strings
        };
        
        Debug.WriteLine($"[Frontend] {GetType().Name} initialized with base URL: {_baseUrl}");
    }

    /// <summary>
    /// Adds the authentication token to the request headers
    /// </summary>
    protected async Task AddAuthenticationHeaderAsync()
    {
        try
        {
            var token = await _authService.GetAuthTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                Debug.WriteLine($"[Frontend] Authentication header added to {GetType().Name}");
                
                // Debug: Print token details
                Debug.WriteLine($"[Frontend] Token length: {token.Length} characters");
                Debug.WriteLine($"[Frontend] Token preview: {token.Substring(0, Math.Min(50, token.Length))}...");
                
                // Try to decode token payload (base64)
                try
                {
                    var parts = token.Split('.');
                    if (parts.Length >= 2)
                    {
                        var payload = parts[1];
                        // Add padding if needed
                        int mod = payload.Length % 4;
                        if (mod != 0) payload += new string('=', 4 - mod);
                        
                        var payloadBytes = Convert.FromBase64String(payload);
                        var payloadJson = System.Text.Encoding.UTF8.GetString(payloadBytes);
                        Debug.WriteLine($"[Frontend] Token payload: {payloadJson}");
                    }
                }
                catch (Exception decodeEx)
                {
                    Debug.WriteLine($"[Frontend] Could not decode token: {decodeEx.Message}");
                }
            }
            else
            {
                Debug.WriteLine($"[Frontend] Warning: No auth token available for {GetType().Name}");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Error adding authentication header: {ex.Message}");
        }
    }

    /// <summary>
    /// Ensures the request has a valid authentication header
    /// </summary>
    protected async Task EnsureAuthenticatedAsync()
    {
        if (await _authService.IsAuthenticatedAsync())
        {
            // Skip the expensive MSAL silent refresh if the token was saved recently
            // (e.g. right after login). Access tokens are valid for ~60-90 minutes,
            // so refreshing within 4 minutes of save is wasteful. This prevents 6+
            // redundant MSAL roundtrips when multiple repositories load in parallel.
            var tokenAge = DateTime.UtcNow - _authService.LastTokenSaveTimeUtc;
            if (tokenAge.TotalMinutes > 4)
            {
                await _authService.TryRefreshAccessTokenSilentlyAsync();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Skipping silent refresh - token is only {tokenAge.TotalSeconds:F0}s old");
            }
        }

        await AddAuthenticationHeaderAsync();
    }

    protected async Task<bool> HandleUnauthorizedAsync()
    {
        try
        {
            // First attempt: maybe token just expired - refresh silently and let caller retry if desired.
            if (await _authService.TryRefreshAccessTokenSilentlyAsync())
            {
                await AddAuthenticationHeaderAsync();
                return true;
            }

            // UI required: signal once globally.
            if (Interlocked.Exchange(ref _authRequiredNotified, 1) == 0)
            {
                _authService.NotifyAuthRequired();
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    public static void ResetAuthRequiredNotification()
    {
        Interlocked.Exchange(ref _authRequiredNotified, 0);
    }
}
