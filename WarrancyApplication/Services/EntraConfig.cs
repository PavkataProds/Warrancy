using Microsoft.Identity.Client;

namespace WarrancyApplication.Services;

/// <summary>
/// Microsoft Entra (Azure AD B2C) authentication configuration
/// </summary>
public static class EntraConfig
{
    // Your Microsoft Entra configuration
    public const string Authority = "https://warrancy.ciamlogin.com/warrancy.onmicrosoft.com/SignUpSignInGoogle";
    public const string ClientId = "5c02cf35-c085-4edb-97f7-4983ab33d55d";
    public const string RedirectUri = "msal5c02cf35-c085-4edb-97f7-4983ab33d55d://auth";
    
    // Scopes for authentication - Request API token for your backend
    public static string[] Scopes = { 
        "api://5c02cf35-c085-4edb-97f7-4983ab33d55d/access",  // Your API scope - THIS IS THE KEY CHANGE!
        "openid",           // Required for OpenID Connect authentication
        "profile",          // Required for name, given_name, family_name claims
        "email",            // Required for email claim
        "offline_access"    // Required for refresh tokens (silent authentication)
    };
    
    // iOS Keychain Security Group.
    // For MSAL.NET iOS token cache, the recommended shared group is "com.microsoft.adalcache".
    // This requires Keychain Sharing entitlements and proper signing (Team ID) on real devices.
    public const string IOSKeychainSecurityGroup = "com.microsoft.adalcache";
    
    // Parent window/activity for Android and Windows
    public static object? ParentWindow { get; set; }
    
    // MSAL Public Client Application (singleton)
    private static IPublicClientApplication? _publicClientApp;
    
    /// <summary>
    /// Force recreate the MSAL client (useful for keychain issues)
    /// </summary>
    public static void ResetClientApp()
    {
        _publicClientApp = null;
    }
    
    /// <summary>
    /// Gets or creates the MSAL Public Client Application
    /// </summary>
    public static IPublicClientApplication PublicClientApp
    {
        get
        {
            if (_publicClientApp == null)
            {
                try
                {
                    var builder = PublicClientApplicationBuilder
                        .Create(ClientId)
                        .WithAuthority(Authority)
                        .WithRedirectUri(RedirectUri);

#if ANDROID
                    builder = builder.WithParentActivityOrWindow(() => ParentWindow);
#elif IOS
                    // On iOS, MSAL uses the keychain for token caching.
                    // The app is signed with a Team ID on ALL builds (simulator + device)
                    // so $(AppIdentifierPrefix) in Entitlements.plist resolves correctly.
                    // This allows keychain access groups to work everywhere.
                    System.Diagnostics.Debug.WriteLine($"[EntraConfig] Setting iOS keychain security group: {IOSKeychainSecurityGroup}");
                    builder = builder.WithIosKeychainSecurityGroup(IOSKeychainSecurityGroup);
#endif

                    var app = builder.Build();

                    // Persist the token cache to disk so refresh tokens survive app restarts.
                    // Without this, the in-memory cache is lost when the OS kills the process
                    // and the user is forced to re-authenticate interactively.
                    TokenCacheHelper.EnableSerialization(app.UserTokenCache);

                    System.Diagnostics.Debug.WriteLine("[EntraConfig] MSAL Public Client Application created successfully");

                    _publicClientApp = app;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[EntraConfig] Error creating MSAL client: {ex.Message}");
                    throw;
                }
            }

            return _publicClientApp;
        }
    }
}
