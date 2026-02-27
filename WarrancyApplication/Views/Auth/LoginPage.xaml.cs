using System.Diagnostics;
using Microsoft.Identity.Client;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Auth;

public partial class LoginPage : ContentPage
{
    private readonly AuthenticationService _authService;
    private readonly UserApiClient _userApiClient;

    public LoginPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        _userApiClient = new UserApiClient();
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        await SignInWithEntra();
    }

    private async void OnGoogleSignInClicked(object sender, EventArgs e)
    {
        // Google sign-in goes through Microsoft Entra's federated identity
        // The user will be redirected to Google's sign-in page via Entra
        await SignInWithEntra("google.com");
    }

    private async void OnAppleSignInClicked(object sender, EventArgs e)
    {
        // Apple sign-in goes through Microsoft Entra's federated identity
        // The user will be redirected to Apple's sign-in page via Entra
        await SignInWithEntra("apple.com");
    }

    /// <summary>
    /// Clear MSAL cache to resolve keychain access group issues
    /// </summary>
    private async Task ClearMsalCacheAsync()
    {
        try
        {
            Debug.WriteLine("[LoginPage] Clearing MSAL cache to resolve keychain issues...");
            var accounts = await EntraConfig.PublicClientApp.GetAccountsAsync();
            
            foreach (var account in accounts)
            {
                await EntraConfig.PublicClientApp.RemoveAsync(account);
                Debug.WriteLine($"[LoginPage] Removed cached account: {account.Username}");
            }
            
            Debug.WriteLine("[LoginPage] MSAL cache cleared successfully");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Error clearing MSAL cache: {ex.Message}");
        }
    }

    /// <summary>
    /// Force recreate MSAL client to ensure correct keychain configuration
    /// </summary>
    private async Task RecreateClientAsync()
    {
        try
        {
            Debug.WriteLine("[LoginPage] Recreating MSAL client with fresh keychain configuration...");
            
            // Clear existing cache first
            await ClearMsalCacheAsync();
            
            // Reset and force recreation of the MSAL client
            EntraConfig.ResetClientApp();
            
            Debug.WriteLine("[LoginPage] MSAL client reset - will be recreated on next access");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Error recreating MSAL client: {ex.Message}");
        }
    }

    private async Task SignInWithEntra(string? domainHint = null)
    {
        try
        {
            // Show loading with animation
            await ShowLoadingAsync(true);

            Debug.WriteLine("[LoginPage] Starting authentication with Microsoft Entra...");

            // Get the MSAL public client application
            var publicClientApp = EntraConfig.PublicClientApp;

            // Check if there are cached accounts for silent auth
            var accounts = await publicClientApp.GetAccountsAsync();
            AuthenticationResult? authResult = null;

            // Try silent auth first if we have cached accounts
            if (accounts.Any())
            {
                try
                {
                    Debug.WriteLine("[LoginPage] Attempting silent authentication...");
                    authResult = await publicClientApp
                        .AcquireTokenSilent(EntraConfig.Scopes, accounts.FirstOrDefault())
                        .ExecuteAsync();
                    
                    Debug.WriteLine("[LoginPage] Silent authentication successful!");
                }
                catch (MsalUiRequiredException)
                {
                    Debug.WriteLine("[LoginPage] Silent authentication failed - UI required");
                    // Will fall through to interactive auth
                }
            }

            // If silent auth didn't work, do interactive auth
            if (authResult == null)
            {
                Debug.WriteLine($"[LoginPage] Starting interactive authentication (domainHint={domainHint ?? "none"})...");
                
                var extraParams = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(domainHint))
                    extraParams["domain_hint"] = domainHint;

#if ANDROID
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithParentActivityOrWindow(EntraConfig.ParentWindow)
                    .WithPrompt(Prompt.SelectAccount);
                if (extraParams.Count > 0)
                    builder = builder.WithExtraQueryParameters(extraParams);
                authResult = await builder.ExecuteAsync();
#elif IOS || MACCATALYST
                // For iOS, use system browser (Safari View Controller) instead of embedded web view
                // This complies with Google's "Use secure browsers" policy
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithUseEmbeddedWebView(false)
                    .WithPrompt(Prompt.SelectAccount);
                if (extraParams.Count > 0)
                    builder = builder.WithExtraQueryParameters(extraParams);
                authResult = await builder.ExecuteAsync();
#else
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithPrompt(Prompt.SelectAccount);
                if (extraParams.Count > 0)
                    builder = builder.WithExtraQueryParameters(extraParams);
                authResult = await builder.ExecuteAsync();
#endif
            }

            if (authResult != null)
            {
                Debug.WriteLine("[LoginPage] Authentication successful!");
                Debug.WriteLine($"[LoginPage] User: {authResult.Account?.Username}");

                // Extract user information
                string userId = authResult.UniqueId ?? authResult.Account?.HomeAccountId?.Identifier ?? Guid.NewGuid().ToString();
                
                // Extract display name from claims - try multiple claim types
                string userName = authResult.ClaimsPrincipal?.FindFirst("name")?.Value 
                    ?? authResult.ClaimsPrincipal?.FindFirst("given_name")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name")?.Value
                    ?? "User";
                
                // Extract email - try multiple claim types for external providers
                string userEmail = 
                    // Try standard email claims first (most common for external providers)
                    authResult.ClaimsPrincipal?.FindFirst("email")?.Value 
                    ?? authResult.ClaimsPrincipal?.FindFirst("emails")?.Value
                    // Try account username if it's a real email (not Entra internal)
                    ?? (authResult.Account?.Username?.Contains("@") == true && 
                        !authResult.Account.Username.Contains("@warrancy.onmicrosoft.com") 
                        ? authResult.Account.Username 
                        : null)
                    // Try preferred_username
                    ?? authResult.ClaimsPrincipal?.FindFirst("preferred_username")?.Value
                    // Try standard claim types
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/upn")?.Value
                    // Try Entra-specific claims
                    ?? authResult.ClaimsPrincipal?.FindFirst("signInNames.emailAddress")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("extension_SignInName")?.Value
                    ?? "";

                // If we still don't have a valid email or it's the Entra internal one, search all claims
                if (string.IsNullOrEmpty(userEmail) || userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                {
                    Debug.WriteLine("[LoginPage] Primary email not found or is Entra internal, searching all claims...");
                    
                    // Try to find any claim that looks like a real email
                    var emailClaim = authResult.ClaimsPrincipal?.Claims
                        .FirstOrDefault(c => !string.IsNullOrEmpty(c.Value) &&
                                            c.Value.Contains("@") && 
                                            !c.Value.Contains("@warrancy.onmicrosoft.com") &&
                                            c.Value.Contains(".") &&
                                            // Must be a reasonable email format
                                            System.Text.RegularExpressions.Regex.IsMatch(c.Value, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));
                    
                    if (emailClaim != null)
                    {
                        userEmail = emailClaim.Value;
                        Debug.WriteLine($"[LoginPage] Found real email in claim '{emailClaim.Type}': {userEmail}");
                    }
                    else if (userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                    {
                        Debug.WriteLine($"[LoginPage] WARNING: Only found Entra internal email: {userEmail}");
                        Debug.WriteLine("[LoginPage] This may not be the user's real email address");
                    }
                }

                // Determine provider from email or claims
                string provider = DetermineProvider(userEmail, authResult);

                Debug.WriteLine($"[LoginPage] ===== Authentication Result =====");
                Debug.WriteLine($"[LoginPage] User ID: {userId}");
                Debug.WriteLine($"[LoginPage] Display Name from token: {userName}");
                Debug.WriteLine($"[LoginPage] Email: {userEmail}");
                Debug.WriteLine($"[LoginPage] Provider: {provider}");
                Debug.WriteLine($"[LoginPage] ================================");
                
                // Debug: Print all claims to see what we're getting
                Debug.WriteLine("[LoginPage] All claims received:");
                foreach (var claim in authResult.ClaimsPrincipal?.Claims ?? Enumerable.Empty<System.Security.Claims.Claim>())
                {
                    Debug.WriteLine($"  [{claim.Type}] = {claim.Value}");
                }
                Debug.WriteLine("[LoginPage] ================================");

                // Ensure we have a valid GUID for userId
                Guid userGuid;
                if (!Guid.TryParse(userId, out userGuid))
                {
                    userGuid = GenerateDeterministicGuid(userId);
                    Debug.WriteLine($"[LoginPage] Generated GUID from user ID: {userGuid}");
                }

                // IMPORTANT FIX: First save authentication with token for API calls to work
                await _authService.SaveAuthenticationAsync(
                    authResult.AccessToken,
                    userGuid,
                    userName, // Temporary - will be updated below if user exists in DB
                    userEmail,
                    provider
                );

                Debug.WriteLine("[LoginPage] Initial authentication saved");

                // Now check if user exists in database and get their current name
                try
                {
                    Debug.WriteLine("[LoginPage] Checking for existing user in database...");
                    var existingUser = await _userApiClient.GetCurrentUserAsync();
                    
                    if (existingUser != null)
                    {
                        Debug.WriteLine($"[LoginPage] Found existing user in database: {existingUser.Name}");
                        Debug.WriteLine($"[LoginPage] Database name: '{existingUser.Name}' vs Token name: '{userName}'");
                        
                        // Use the name from database instead of token (this preserves user's updates)
                        if (!string.IsNullOrEmpty(existingUser.Name) && existingUser.Name != userName)
                        {
                            Debug.WriteLine($"[LoginPage] ? Using updated name from database: {existingUser.Name}");
                            userName = existingUser.Name;
                            
                            // Update SecureStorage with the database name
                            await _authService.SaveAuthenticationAsync(
                                authResult.AccessToken,
                                userGuid,
                                userName, // Use database name
                                userEmail,
                                provider
                            );
                            
                            Debug.WriteLine("[LoginPage] Authentication updated with database name");
                        }
                        else
                        {
                            Debug.WriteLine($"[LoginPage] Database name matches token name, no update needed");
                        }
                    }
                    else
                    {
                        Debug.WriteLine("[LoginPage] User not found in database (new user or sync pending)");
                        Debug.WriteLine("[LoginPage] Using name from token");
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[LoginPage] Warning: Could not fetch user from database: {ex.Message}");
                    Debug.WriteLine("[LoginPage] Continuing with token name (user may be new or backend unavailable)");
                }

                Debug.WriteLine($"[LoginPage] Final name being used: {userName}");

                // Navigate to main app - use MainTabbedPage instead of AppShell
                // Shell is broken on .NET 9 iOS (see SHELL_BUG_NET9_IOS.md)
                Application.Current!.MainPage = new MainTabbedPage();
            }
            else
            {
                throw new InvalidOperationException("Authentication result is null");
            }
        }
        catch (MsalClientException ex) when (ex.ErrorCode == "authentication_canceled")
        {
            Debug.WriteLine("[LoginPage] User cancelled authentication");
            await DisplayAlert("Cancelled", "Sign-in was cancelled.", "OK");
        }
        catch (MsalException ex)
        {
            Debug.WriteLine($"[LoginPage] MSAL error: {ex.ErrorCode} - {ex.Message}");
            
            // Check if this is a keychain access error
            if (ex.Message.Contains("keychain", StringComparison.OrdinalIgnoreCase) || 
                ex.Message.Contains("entitlements", StringComparison.OrdinalIgnoreCase) ||
                ex.ErrorCode.Contains("missing_entitlements", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("com.com", StringComparison.OrdinalIgnoreCase)) // Catch the typo case
            {
                Debug.WriteLine("[LoginPage] Detected keychain access error - recreating MSAL client");
                await RecreateClientAsync();
                
                await DisplayAlert("Keychain Error Fixed", 
                    $"Keychain configuration has been reset. Please try signing in again.\n\nThe issue: {ex.ErrorCode}\n{ex.Message}", 
                    "Try Again");
            }
            else
            {
                await DisplayAlert("Authentication Error", $"Failed to sign in.\n\nError: {ex.ErrorCode}\n{ex.Message}", "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Authentication error: {ex.Message}");
            await DisplayAlert("Authentication Error", $"Failed to sign in. Please try again.\n\nError: {ex.Message}", "OK");
        }
        finally
        {
            await ShowLoadingAsync(false);
        }
    }

    private string DetermineProvider(string email, AuthenticationResult authResult)
    {
        // Try to determine from identity provider claim
        var idpClaim = authResult.ClaimsPrincipal?.FindFirst("idp")?.Value;
        if (!string.IsNullOrEmpty(idpClaim))
        {
            if (idpClaim.Contains("google", StringComparison.OrdinalIgnoreCase))
                return "Google";
            if (idpClaim.Contains("facebook", StringComparison.OrdinalIgnoreCase))
                return "Facebook";
        }

        // Fallback: check email domain
        if (email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
            return "Google";
        
        // Default to the issuer or "Microsoft"
        return "Microsoft Entra";
    }

    private static Guid GenerateDeterministicGuid(string input)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
        return new Guid(hash);
    }

    private async Task ShowLoadingAsync(bool show)
    {
        if (show)
        {
            LoadingContainer.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            LoadingContainer.Opacity = 0;
            await LoadingContainer.FadeTo(1, 250, Easing.CubicOut);
        }
        else
        {
            await LoadingContainer.FadeTo(0, 200, Easing.CubicIn);
            LoadingIndicator.IsRunning = false;
            LoadingContainer.IsVisible = false;
        }
    }

    private async void OnTermsClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Terms of Service", "Terms of Service page will be displayed here.", "OK");
    }

    private async void OnPrivacyClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Privacy Policy", "Privacy Policy page will be displayed here.", "OK");
    }
}
