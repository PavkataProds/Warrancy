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
    
    // iOS Keychain Security Group (must match your bundle identifier prefix)
    public const string IOSKeychainSecurityGroup = "com.warrancy.app";
    
    // Parent window/activity for Android and Windows
    public static object? ParentWindow { get; set; }
    
    // MSAL Public Client Application (singleton)
    private static IPublicClientApplication? _publicClientApp;
    
    /// <summary>
    /// Gets or creates the MSAL Public Client Application
    /// </summary>
    public static IPublicClientApplication PublicClientApp
    {
        get
        {
            if (_publicClientApp == null)
            {
                var builder = PublicClientApplicationBuilder
                    .Create(ClientId)
                    .WithAuthority(Authority)
                    .WithRedirectUri(RedirectUri);

#if ANDROID
                builder = builder.WithParentActivityOrWindow(() => ParentWindow);
#elif IOS
                builder = builder.WithIosKeychainSecurityGroup(IOSKeychainSecurityGroup);
#endif

                _publicClientApp = builder.Build();
            }

            return _publicClientApp;
        }
    }
}
