using System.Diagnostics;
using Microsoft.Identity.Client;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Auth;

public partial class LoginPage : ContentPage
{
    private readonly AuthenticationService _authService;
    private bool _forceAccountSelection = false; // Flag to force account picker

    public LoginPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
    }

    private async void OnGoogleSignInClicked(object sender, EventArgs e)
    {
        await SignInWithProvider("Google");
    }

    private async void OnFacebookSignInClicked(object sender, EventArgs e)
    {
        await SignInWithProvider("Facebook");
    }

    private async void OnEmailSignInClicked(object sender, EventArgs e)
    {
        // TODO: Implement email/password sign in
        await DisplayAlert("Coming Soon", "Email sign-in will be available soon. Please use Google or Facebook for now.", "OK");
    }

    private async Task SignInWithProvider(string provider)
    {
        try
        {
            // Show loading with animation
            await ShowLoadingAsync(true);

            Debug.WriteLine($"[LoginPage] Starting {provider} authentication with Microsoft Entra (MSAL)...");

            // Get the MSAL public client application
            var publicClientApp = EntraConfig.PublicClientApp;

            // Check if there are cached accounts
            var accounts = await publicClientApp.GetAccountsAsync();
            AuthenticationResult? authResult = null;

            // Only try silent auth if NOT forcing account selection
            if (!_forceAccountSelection)
            {
                try
                {
                    // Try to acquire token silently if account exists
                    if (accounts.Any())
                    {
                        Debug.WriteLine("[LoginPage] Attempting silent authentication...");
                        authResult = await publicClientApp
                            .AcquireTokenSilent(EntraConfig.Scopes, accounts.FirstOrDefault())
                            .ExecuteAsync();
                        
                        Debug.WriteLine("[LoginPage] Silent authentication successful!");
                    }
                }
                catch (MsalUiRequiredException)
                {
                    Debug.WriteLine("[LoginPage] Silent authentication failed - UI required");
                    // Silent auth failed, need interactive login
                }
            }
            else
            {
                Debug.WriteLine("[LoginPage] Forcing account selection - skipping silent auth");
                _forceAccountSelection = false; // Reset flag
            }

            // If silent auth failed or no accounts, do interactive login
            if (authResult == null)
            {
                Debug.WriteLine("[LoginPage] Starting interactive authentication...");
                
#if ANDROID
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithParentActivityOrWindow(EntraConfig.ParentWindow);

                // If there are multiple accounts, show account picker
                if (accounts.Any())
                {
                    builder = builder.WithPrompt(Prompt.SelectAccount); // Force account selection
                    Debug.WriteLine("[LoginPage] Account picker enabled - user can choose account");
                }

                authResult = await builder.ExecuteAsync();
#elif IOS || MACCATALYST
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithUseEmbeddedWebView(true); // Use embedded browser on iOS

                // If there are multiple accounts, show account picker
                if (accounts.Any())
                {
                    builder = builder.WithPrompt(Prompt.SelectAccount); // Force account selection
                    Debug.WriteLine("[LoginPage] Account picker enabled - user can choose account");
                }

                authResult = await builder.ExecuteAsync();
#else
                authResult = await publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithPrompt(accounts.Any() ? Prompt.SelectAccount : Prompt.NoPrompt)
                    .ExecuteAsync();
#endif
            }

            if (authResult != null)
            {
                Debug.WriteLine("[LoginPage] Authentication successful!");
                Debug.WriteLine($"[LoginPage] Access Token: {authResult.AccessToken?.Substring(0, Math.Min(20, authResult.AccessToken.Length))}...");
                Debug.WriteLine($"[LoginPage] ID Token: {authResult.IdToken?.Substring(0, Math.Min(20, authResult.IdToken?.Length ?? 0))}...");
                Debug.WriteLine($"[LoginPage] User: {authResult.Account?.Username}");
                Debug.WriteLine($"[LoginPage] User ID (UniqueId): {authResult.UniqueId}");

                // Extract user information
                string userId = authResult.UniqueId ?? authResult.Account?.HomeAccountId?.Identifier ?? Guid.NewGuid().ToString();
                string userName = authResult.Account?.Username ?? authResult.ClaimsPrincipal?.FindFirst("name")?.Value ?? "User";
                string userEmail = authResult.Account?.Username ?? authResult.ClaimsPrincipal?.FindFirst("email")?.Value ?? "";

                // Ensure we have a valid GUID for userId
                Guid userGuid;
                if (!Guid.TryParse(userId, out userGuid))
                {
                    // If userId is not a valid GUID, generate a deterministic one from the userId string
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

                Debug.WriteLine($"[LoginPage] Authentication saved successfully");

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
            // User cancelled the authentication
            Debug.WriteLine($"[LoginPage] User cancelled authentication");
            await DisplayAlert("Cancelled", "Sign-in was cancelled.", "OK");
        }
        catch (MsalException ex)
        {
            Debug.WriteLine($"[LoginPage] MSAL error: {ex.ErrorCode} - {ex.Message}");
            Debug.WriteLine($"[LoginPage] Stack trace: {ex.StackTrace}");
            await DisplayAlert("Authentication Error", $"Failed to sign in with {provider}.\n\nError: {ex.ErrorCode}\n{ex.Message}", "OK");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Authentication error: {ex.Message}");
            Debug.WriteLine($"[LoginPage] Stack trace: {ex.StackTrace}");
            await DisplayAlert("Authentication Error", $"Failed to sign in with {provider}. Please try again.\n\nError: {ex.Message}", "OK");
        }
        finally
        {
            // Hide loading with animation
            await ShowLoadingAsync(false);
        }
    }

    /// <summary>
    /// Handle "Switch Account" button click
    /// Clears MSAL cache and forces account selection on next login
    /// </summary>
    private async void OnSwitchAccountClicked(object sender, EventArgs e)
    {
        try
        {
            var confirm = await DisplayAlert(
                "Switch Account",
                "This will sign you out and allow you to sign in with a different account. Continue?",
                "Yes",
                "Cancel"
            );

            if (!confirm)
                return;

            Debug.WriteLine("[LoginPage] User requested account switch");

            // Sign out completely (clears MSAL cache)
            await _authService.SignOutAsync();

            // Set flag to force account selection
            _forceAccountSelection = true;

            await DisplayAlert("Signed Out", "You've been signed out. Tap a sign-in button to choose a different account.", "OK");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Error switching account: {ex.Message}");
            await DisplayAlert("Error", "Failed to switch account. Please try again.", "OK");
        }
    }

    /// <summary>
    /// Generates a deterministic GUID from a string (for non-GUID user IDs)
    /// </summary>
    private static Guid GenerateDeterministicGuid(string input)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
        return new Guid(hash);
    }

    /// <summary>
    /// Show or hide loading indicator with smooth animation
    /// </summary>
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
        // TODO: Navigate to Terms of Service page or open URL
        await DisplayAlert("Terms of Service", "Terms of Service page will be displayed here.", "OK");
    }

    private async void OnPrivacyClicked(object sender, EventArgs e)
    {
        // TODO: Navigate to Privacy Policy page or open URL
        await DisplayAlert("Privacy Policy", "Privacy Policy page will be displayed here.", "OK");
    }
}
