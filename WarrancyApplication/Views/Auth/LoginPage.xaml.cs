using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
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

    private async void OnGoogleSignInClicked(object sender, EventArgs e)
    {
        await SignInWithGoogleAsync();
    }

    private async void OnAppleSignInClicked(object sender, EventArgs e)
    {
        await SignInWithAppleNativeAsync();
    }

    // ── Apple Sign In ─────────────────────────────────────────────────────

    private async Task SignInWithAppleNativeAsync()
    {
        try
        {
            await ShowLoadingAsync(true);
            Debug.WriteLine("[LoginPage] Starting native Apple Sign In...");

            var appleService = IPlatformApplication.Current!.Services
                .GetRequiredService<IAppleSignInService>();

            if (!appleService.IsAvailable)
            {
                await DisplayAlert("Not Available", "Apple Sign In is only available on iOS and macOS.", "OK");
                return;
            }

            AppleSignInResult? credential;
            try
            {
                credential = await appleService.SignInAsync();
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("[LoginPage] Apple Sign In cancelled by user");
                await DisplayAlert("Cancelled", "Sign-in was cancelled.", "OK");
                return;
            }

            if (credential is null)
            {
                await DisplayAlert("Sign-In Failed",
                    "Apple Sign In did not return credentials. Please try again.", "OK");
                return;
            }

            var name       = $"{credential.GivenName ?? ""} {credential.FamilyName ?? ""}".Trim();
            var deviceInfo = $"{DeviceInfo.Platform} {DeviceInfo.Model} ({DeviceInfo.Name})";

            var exchangeResult = await _authService.ExchangeAppleTokenAsync(
                credential.IdentityToken,
                credential.Email,
                name,
                deviceInfo);

            if (!exchangeResult.Success)
            {
                Debug.WriteLine($"[LoginPage] Apple exchange failed: {exchangeResult.Error}");
#if DEBUG
                await DisplayAlert("Sign-In Failed", $"Apple exchange error:\n{exchangeResult.Error}", "OK");
#else
                await DisplayAlert("Sign-In Failed",
                    "Could not authenticate with Apple. Please try again.", "OK");
#endif
                return;
            }

            string userName  = exchangeResult.Name;
            string userEmail = exchangeResult.Email;

            try
            {
                var existingUser = await _userApiClient.GetCurrentUserAsync();
                if (existingUser != null)
                {
                    bool isPlaceholder = existingUser.Name is "Unknown User" or "User" or null or "";
                    if (!isPlaceholder)
                        userName = existingUser.Name;

                    if (existingUser.Email.EndsWith("@warrancy.onmicrosoft.com") &&
                        !string.IsNullOrEmpty(userEmail) &&
                        !userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                        await _userApiClient.FixEmailAsync(userEmail);
                }
                else
                {
                    var registered = await _userApiClient.RegisterMeAsync(userName, userEmail, "Apple");
                    if (registered != null)
                    {
                        if (!string.IsNullOrEmpty(registered.Name) && registered.Name != "User")
                            userName = registered.Name;
                        if (!string.IsNullOrEmpty(registered.Email))
                            userEmail = registered.Email;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoginPage] Warning: Could not fetch/create user from DB: {ex.Message}");
            }

            await _authService.UpdateStoredNameAsync(userName);
            Debug.WriteLine($"[LoginPage] Apple Sign In complete - name: {userName}, email: {userEmail}");

            await CompleteSignInAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Apple Sign In error: {ex.Message}");
            await DisplayAlert("Authentication Error",
                $"Failed to sign in with Apple. Please try again.\n\nError: {ex.Message}", "OK");
        }
        finally
        {
            await ShowLoadingAsync(false);
        }
    }

    // ── Google Sign In ────────────────────────────────────────────────────

    private async Task SignInWithGoogleAsync()
    {
        try
        {
            await ShowLoadingAsync(true);
            Debug.WriteLine("[LoginPage] Starting native Google Sign-In...");

            var googleService = IPlatformApplication.Current!.Services
                .GetRequiredService<IGoogleSignInService>();

            GoogleSignInResult? credential;
            try
            {
                credential = await googleService.SignInAsync();
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("[LoginPage] Google Sign-In cancelled by user");
                await DisplayAlert("Cancelled", "Sign-in was cancelled.", "OK");
                return;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoginPage] Google Sign-In exception: {ex.Message}");
                await DisplayAlert("Sign-In Failed", $"Google Sign-In error:\n\n{ex.Message}", "OK");
                return;
            }

            if (credential is null)
            {
                await DisplayAlert("Sign-In Failed",
                    "Google Sign-In did not return credentials. Please try again.", "OK");
                return;
            }

            var deviceInfo = $"{DeviceInfo.Platform} {DeviceInfo.Model} ({DeviceInfo.Name})";

            var exchangeResult = await _authService.ExchangeGoogleTokenAsync(
                credential.IdToken,
                credential.Email,
                credential.DisplayName,
                deviceInfo);

            if (!exchangeResult.Success)
            {
                Debug.WriteLine($"[LoginPage] Google exchange failed: {exchangeResult.Error}");
#if DEBUG
                await DisplayAlert("Sign-In Failed", $"Google exchange error:\n{exchangeResult.Error}", "OK");
#else
                await DisplayAlert("Sign-In Failed",
                    "Could not authenticate with Google. Please try again.", "OK");
#endif
                return;
            }

            string userName  = exchangeResult.Name;
            string userEmail = exchangeResult.Email;

            try
            {
                var existingUser = await _userApiClient.GetCurrentUserAsync();
                if (existingUser != null)
                {
                    bool isPlaceholder = existingUser.Name is "Unknown User" or "User" or null or "";
                    if (!isPlaceholder)
                        userName = existingUser.Name;
                }
                else
                {
                    var registered = await _userApiClient.RegisterMeAsync(userName, userEmail, "Google");
                    if (registered != null)
                    {
                        if (!string.IsNullOrEmpty(registered.Name) && registered.Name != "User")
                            userName = registered.Name;
                        if (!string.IsNullOrEmpty(registered.Email))
                            userEmail = registered.Email;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoginPage] Warning: Could not fetch/create user from DB: {ex.Message}");
            }

            await _authService.UpdateStoredNameAsync(userName);
            Debug.WriteLine($"[LoginPage] Google Sign-In complete - name: {userName}, email: {userEmail}");

            await CompleteSignInAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Google Sign-In error: {ex.Message}");
            await DisplayAlert("Authentication Error",
                $"Failed to sign in with Google. Please try again.\n\nError: {ex.Message}", "OK");
        }
        finally
        {
            await ShowLoadingAsync(false);
        }
    }

    // ── Shared post-auth steps ─────────────────────────────────────────────

    private async Task CompleteSignInAsync()
    {
        if (!Preferences.Get("language_chosen", false))
        {
#if ANDROID
            var langModal = new LanguagePickerModal();
            await Navigation.PushModalAsync(langModal, false);
            while (Navigation.ModalStack.Contains(langModal))
                await Task.Delay(50);
            var langCode = langModal.ChosenLanguageCode;
#else
            var langChoice = await DisplayActionSheet(
                "Choose your language / Изберете език",
                null, null,
                "English", "Български");
            var langCode = langChoice == "Български" ? "bg" : "en";
#endif
            Preferences.Set("app_language", langCode);
            Preferences.Set("language_chosen", true);
            Services.LocalizationService.Instance.SetLanguage(langCode);
        }

        if (!Preferences.Get("tos_accepted", false))
        {
            bool accepted = await ShowTosAcceptanceAsync();
            if (!accepted)
            {
                await _authService.ClearAuthenticationAsync();
                await ShowLoadingAsync(false);
                return;
            }
            Preferences.Set("tos_accepted", true);
        }

#if ANDROID
        Application.Current!.MainPage = new AppShell();
#else
        Application.Current!.MainPage = new MainTabbedPage();
#endif

        // Check server-side flag so the tutorial is skipped on any device the user has already used
        bool hasSeenTutorial = false;
        try
        {
            var user = await _userApiClient.GetCurrentUserAsync();
            if (user != null)
                hasSeenTutorial = user.HasSeenTutorial;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Could not fetch tutorial flag: {ex.Message}");
            // Fall back to local Preferences if backend unreachable
            hasSeenTutorial = Preferences.Get("tutorial_shown", false);
        }

        if (!hasSeenTutorial)
        {
            await Task.Delay(400);
            await Application.Current!.MainPage.Navigation.PushModalAsync(
                new Views.Shared.TutorialPage(), animated: true);
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────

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

    private async Task<bool> ShowTosAcceptanceAsync()
    {
#if ANDROID
        var tosModal = new TosAcceptanceModal();
        await Navigation.PushModalAsync(tosModal, false);
        while (Navigation.ModalStack.Contains(tosModal))
            await Task.Delay(50);
        return tosModal.WasAccepted;
#elif IOS || MACCATALYST
        var tcs = new TaskCompletionSource<bool>();
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            var alert = UIKit.UIAlertController.Create(
                "Terms & Privacy Policy",
                "By using Warrancy you agree to our Terms of Service and Privacy Policy. You must accept to continue.",
                UIKit.UIAlertControllerStyle.Alert);
            alert.AddAction(UIKit.UIAlertAction.Create("Accept", UIKit.UIAlertActionStyle.Default, _ => tcs.TrySetResult(true)));
            alert.AddAction(UIKit.UIAlertAction.Create("Decline", UIKit.UIAlertActionStyle.Destructive, _ => tcs.TrySetResult(false)));
            Platform.GetCurrentUIViewController()?.PresentViewController(alert, animated: true, completionHandler: null);
        });
        return await tcs.Task;
#else
        return await DisplayAlert(
            "Terms & Privacy Policy",
            "By using Warrancy you agree to our Terms of Service and Privacy Policy. You must accept to continue.",
            "Accept", "Decline");
#endif
    }

    private async void OnTermsClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new Settings.TermsOfServicePage());
    }

    private async void OnPrivacyClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new Settings.PrivacyPolicyPage());
    }
}
