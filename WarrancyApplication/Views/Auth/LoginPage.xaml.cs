using System.Diagnostics;
using Microsoft.Identity.Client;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Auth;

public partial class LoginPage : ContentPage
{
    private readonly AuthenticationService _authService;

    public LoginPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        await SignInWithEntra();
    }

    private async Task SignInWithEntra()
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
                Debug.WriteLine("[LoginPage] Starting interactive authentication...");
                
#if ANDROID
                authResult = await publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithParentActivityOrWindow(EntraConfig.ParentWindow)
                    .WithPrompt(Prompt.SelectAccount) // Let user choose account
                    .ExecuteAsync();
#elif IOS || MACCATALYST
                authResult = await publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithUseEmbeddedWebView(true)
                    .WithPrompt(Prompt.SelectAccount)
                    .ExecuteAsync();
#else
                authResult = await publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithPrompt(Prompt.SelectAccount)
                    .ExecuteAsync();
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
                    // Try standard email claims first
                    authResult.ClaimsPrincipal?.FindFirst("email")?.Value 
                    ?? authResult.ClaimsPrincipal?.FindFirst("emails")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("preferred_username")?.Value
                    // Try standard claim types
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/upn")?.Value
                    // Try Entra-specific claims
                    ?? authResult.ClaimsPrincipal?.FindFirst("signInNames.emailAddress")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("extension_SignInName")?.Value
                    // Last resort: use account username only if it looks like an email
                    ?? (authResult.Account?.Username?.Contains("@") == true && 
                        !authResult.Account.Username.Contains("@warrancy.onmicrosoft.com") 
                        ? authResult.Account.Username 
                        : "");

                // If we still don't have an email, try to get it from alternative locations
                if (string.IsNullOrEmpty(userEmail) || userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                {
                    // Try to find any claim that looks like an email
                    var emailClaim = authResult.ClaimsPrincipal?.Claims
                        .FirstOrDefault(c => c.Value.Contains("@") && 
                                            !c.Value.Contains("@warrancy.onmicrosoft.com") &&
                                            c.Value.Contains("."));
                    
                    if (emailClaim != null)
                    {
                        userEmail = emailClaim.Value;
                        Debug.WriteLine($"[LoginPage] Found email in claim: {emailClaim.Type}");
                    }
                }

                // Determine provider from email or claims
                string provider = DetermineProvider(userEmail, authResult);

                Debug.WriteLine($"[LoginPage] Display Name: {userName}, Email: {userEmail}, Provider: {provider}");
                
                // Debug: Print all claims to see what we're getting
                Debug.WriteLine("[LoginPage] All claims:");
                foreach (var claim in authResult.ClaimsPrincipal?.Claims ?? Enumerable.Empty<System.Security.Claims.Claim>())
                {
                    Debug.WriteLine($"  {claim.Type}: {claim.Value}");
                }

                // Ensure we have a valid GUID for userId
                Guid userGuid;
                if (!Guid.TryParse(userId, out userGuid))
                {
                    userGuid = GenerateDeterministicGuid(userId);
                    Debug.WriteLine($"[LoginPage] Generated GUID from user ID: {userGuid}");
                }

                // Save authentication to secure storage
                await _authService.SaveAuthenticationAsync(
                    authResult.AccessToken,
                    userGuid,
                    userName,
                    userEmail,
                    provider
                );

                Debug.WriteLine("[LoginPage] Authentication saved successfully");

                // Navigate to main app
                Application.Current!.MainPage = new AppShell();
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
            await DisplayAlert("Authentication Error", $"Failed to sign in.\n\nError: {ex.ErrorCode}\n{ex.Message}", "OK");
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
