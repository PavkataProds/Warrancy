using System.Diagnostics;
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
            // Show loading
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            Debug.WriteLine($"[LoginPage] Starting {provider} authentication...");

            // TODO: Implement Azure AD B2C authentication flow
            // This is where you'll integrate with Microsoft.Identity.Client (MSAL)
            // For now, showing a placeholder
            
            await DisplayAlert(
                $"{provider} Sign-In", 
                $"Azure AD B2C integration with {provider} will be configured here.\n\n" +
                "Steps to implement:\n" +
                "1. Configure Azure AD B2C tenant\n" +
                "2. Set up Google/Facebook identity providers\n" +
                "3. Install Microsoft.Identity.Client NuGet package\n" +
                "4. Implement MSAL authentication flow\n" +
                "5. Handle the token response", 
                "OK"
            );

            // EXAMPLE: After successful authentication with Azure AD B2C:
            // var result = await msalClient.AcquireTokenInteractive(scopes).ExecuteAsync();
            // if (result != null)
            // {
            //     await _authService.SaveAuthenticationAsync(
            //         result.AccessToken,
            //         Guid.Parse(result.UniqueId),
            //         result.Account.Username,
            //         result.Account.Username,
            //         provider
            //     );
            //     
            //     // Navigate to main app
            //     Application.Current.MainPage = new AppShell();
            // }

            // Temporary demo login (remove in production)
            bool useDemoLogin = await DisplayAlert(
                "Demo Mode", 
                "Would you like to use demo login to test the app?", 
                "Yes", 
                "No"
            );

            if (useDemoLogin)
            {
                await DemoLogin(provider);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Authentication error: {ex.Message}");
            await DisplayAlert("Authentication Error", $"Failed to sign in with {provider}. Please try again.", "OK");
        }
        finally
        {
            // Hide loading
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }

    /// <summary>
    /// Demo login for testing - Remove in production
    /// </summary>
    private async Task DemoLogin(string provider)
    {
        try
        {
            // Simulate authentication delay
            await Task.Delay(1000);

            // Use the existing demo user ID
            var userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
            var userName = "John Doe";
            var userEmail = provider == "Google" ? "john.doe@gmail.com" : "john.doe@facebook.com";
            var token = "demo_token_" + Guid.NewGuid().ToString();

            // Save authentication
            await _authService.SaveAuthenticationAsync(token, userId, userName, userEmail, provider);

            Debug.WriteLine($"[LoginPage] Demo login successful with {provider}");

            // Navigate to main app
            Application.Current!.MainPage = new AppShell();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Demo login error: {ex.Message}");
            throw;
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
