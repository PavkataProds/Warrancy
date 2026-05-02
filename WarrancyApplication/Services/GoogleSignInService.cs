using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace WarrancyApplication.Services;

/// <summary>
/// Drives Google Sign-In via OAuth2 PKCE using MAUI's WebAuthenticator.
/// Works on both Android and iOS without any native SDK bindings.
///
/// Setup required (one-time):
///   1. Go to https://console.cloud.google.com → APIs & Services → Credentials
///   2. Create an OAuth 2.0 Client ID of type "Web application"
///      - Add authorised redirect URI: com.warrancy.mobile:/oauth2callback
///   3. Create a separate OAuth 2.0 Client ID of type "Android"
///      - Package name: com.warrancy.mobile
///      - SHA-1 fingerprint from your keystore
///   4. Create a separate OAuth 2.0 Client ID of type "iOS"
///      - Bundle ID: com.warrancy.mobile
///   5. Replace the placeholder below with the Web client ID (used for the token exchange)
/// </summary>
public class GoogleSignInService : IGoogleSignInService
{
    // ── Replace with your Google Cloud "Desktop app" OAuth2 client ID and secret ──
    // Client type: Desktop app (NOT Web application — custom URI schemes require Desktop app type)
    // Both values are from the same credential entry in Google Cloud Console → Credentials
    private const string WebClientId     = "322986091117-h4oheaclsjcc875g9gtnmfutt2rutj0l.apps.googleusercontent.com";
    private const string WebClientSecret = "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";

    private const string AuthEndpoint   = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string TokenEndpoint  = "https://oauth2.googleapis.com/token";
    private const string CallbackScheme = "com.warrancy.mobile";
    private const string CallbackPath   = "/oauth2callback";

    public async Task<GoogleSignInResult?> SignInAsync()
    {
        try
        {
            // Generate PKCE verifier + challenge
            var (verifier, challenge) = GeneratePkce();
            var state = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
                               .Replace("+", "-").Replace("/", "_").TrimEnd('=');

            var authUrl = new UriBuilder(AuthEndpoint)
            {
                Query = BuildQuery(new Dictionary<string, string>
                {
                    ["client_id"]             = WebClientId,
                    ["redirect_uri"]          = $"{CallbackScheme}:{CallbackPath}",
                    ["response_type"]         = "code",
                    ["scope"]                 = "openid email profile",
                    ["code_challenge"]        = challenge,
                    ["code_challenge_method"] = "S256",
                    ["state"]                 = state,
                    ["access_type"]           = "online",
                })
            }.Uri;

            var callbackUri = new Uri($"{CallbackScheme}:{CallbackPath}");

            Debug.WriteLine("[GoogleSignIn] Opening system browser for Google OAuth2...");

            WebAuthenticatorResult result;
            try
            {
                result = await WebAuthenticator.Default.AuthenticateAsync(authUrl, callbackUri);
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("[GoogleSignIn] User cancelled the Google Sign-In browser");
                throw;
            }

            var returnedState = result.Properties.GetValueOrDefault("state");
            if (returnedState != state)
            {
                Debug.WriteLine("[GoogleSignIn] State mismatch — possible CSRF, aborting");
                return null;
            }

            var code = result.Properties.GetValueOrDefault("code");
            if (string.IsNullOrEmpty(code))
            {
                Debug.WriteLine("[GoogleSignIn] No authorization code in callback");
                return null;
            }

            Debug.WriteLine("[GoogleSignIn] Authorization code received, exchanging for tokens...");

            // Exchange code for ID token
            using var http = new HttpClient();
            var tokenResponse = await http.PostAsync(TokenEndpoint, new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["client_id"]     = WebClientId,
                    ["client_secret"] = WebClientSecret,
                    ["code"]          = code,
                    ["code_verifier"] = verifier,
                    ["grant_type"]    = "authorization_code",
                    ["redirect_uri"]  = $"{CallbackScheme}:{CallbackPath}",
                }));

            if (!tokenResponse.IsSuccessStatusCode)
            {
                var err = await tokenResponse.Content.ReadAsStringAsync();
                Debug.WriteLine($"[GoogleSignIn] Token exchange failed: {tokenResponse.StatusCode} — {err}");
                return null;
            }

            var json  = await tokenResponse.Content.ReadAsStringAsync();
            using var doc   = JsonDocument.Parse(json);
            var root  = doc.RootElement;

            var idToken = root.GetProperty("id_token").GetString();
            if (string.IsNullOrEmpty(idToken))
            {
                Debug.WriteLine("[GoogleSignIn] No id_token in response");
                return null;
            }

            // Decode ID token payload to get email/name (no signature verification needed — backend will do that)
            var claims = DecodeJwtPayload(idToken);
            var email  = claims.GetValueOrDefault("email");
            var name   = claims.GetValueOrDefault("name");

            Debug.WriteLine($"[GoogleSignIn] Sign-In successful — email: {email}, name: {name}");
            return new GoogleSignInResult(idToken, email, name);
        }
        catch (TaskCanceledException)
        {
            throw; // let caller handle cancellation
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[GoogleSignIn] Error: {ex.Message}");
            return null;
        }
    }

    // ── PKCE helpers ─────────────────────────────────────────────────────────

    private static (string verifier, string challenge) GeneratePkce()
    {
        var bytes = new byte[32];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        var verifier  = Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var hashBytes = System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
        var challenge = Convert.ToBase64String(hashBytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        return (verifier, challenge);
    }

    private static string BuildQuery(Dictionary<string, string> parameters)
        => string.Join("&", parameters.Select(kv =>
               $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));

    private static Dictionary<string, string> DecodeJwtPayload(string jwt)
    {
        var dict  = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var parts = jwt.Split('.');
        if (parts.Length < 2) return dict;
        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        switch (payload.Length % 4)
        {
            case 2: payload += "=="; break;
            case 3: payload += "=";  break;
        }
        var bytes = Convert.FromBase64String(payload);
        var json  = Encoding.UTF8.GetString(bytes);
        using var doc = JsonDocument.Parse(json);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.String)
                dict[prop.Name] = prop.Value.GetString() ?? "";
        }
        return dict;
    }
}
