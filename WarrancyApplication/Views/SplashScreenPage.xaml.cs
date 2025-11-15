using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;
using System.Diagnostics;

namespace WarrancyApplication.Views;

public partial class SplashScreenPage : ContentPage
{
    private const int MINIMUM_SPLASH_DURATION = 1500; // Minimum 1.5 seconds for smooth animations
    private bool _isAnimating = false;

    public SplashScreenPage()
    {
        InitializeComponent();
        
        // Start animations immediately in constructor
        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (_isAnimating) return;
        _isAnimating = true;

        // Start animations and initialization immediately
        await Task.WhenAll(
            PlayAnimationsAsync(),
            InitializeAppAsync()
        );

        // Navigate to main app
        await NavigateToMainApp();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        
        // Ensure page is visible immediately
        this.Opacity = 1;
    }

    private async Task PlayAnimationsAsync()
    {
        try
        {
            // Start background circle animations (continuous)
            _ = AnimateBackgroundCirclesAsync();

            // Show main content immediately
            MainContent.Opacity = 1;

            // Animate logo with scale and bounce effect (faster)
            await LogoContainer.ScaleTo(1.2, 400, Easing.CubicOut);
            await LogoContainer.ScaleTo(1.0, 150, Easing.CubicIn);

            // Fade in app name with slide up effect (parallel for speed)
            await Task.WhenAll(
                AppName.FadeTo(1, 300, Easing.CubicOut),
                AppName.TranslateTo(0, 0, 300, Easing.CubicOut),
                AppTagline.FadeTo(1, 300, Easing.CubicOut),
                AppTagline.TranslateTo(0, 0, 300, Easing.CubicOut)
            );

            // Show loading indicator and other elements
            await Task.WhenAll(
                LoadingContainer.FadeTo(1, 200, Easing.CubicOut),
                StatusLabel.FadeTo(1, 200, Easing.CubicOut),
                VersionLabel.FadeTo(1, 200, Easing.CubicOut)
            );

            // Start spinning animation for loading ring
            _ = SpinLoadingIndicatorAsync();

            // Ensure minimum splash duration for smooth experience
            await Task.Delay(MINIMUM_SPLASH_DURATION);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Animation error: {ex.Message}");
        }
    }

    private async Task AnimateBackgroundCirclesAsync()
    {
        try
        {
            // Create infinite pulsing animation for background circles
            while (_isAnimating)
            {
                // Check if still on this page
                if (!_isAnimating || Navigation.NavigationStack.LastOrDefault() != this)
                    break;

                await Task.WhenAll(
                    Circle1.ScaleTo(1.2, 2000, Easing.SinInOut),
                    Circle2.ScaleTo(1.3, 2500, Easing.SinInOut)
                );

                await Task.WhenAll(
                    Circle1.ScaleTo(1.0, 2000, Easing.SinInOut),
                    Circle2.ScaleTo(1.0, 2500, Easing.SinInOut)
                );
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Background animation error: {ex.Message}");
        }
    }

    private async Task SpinLoadingIndicatorAsync()
    {
        try
        {
            while (_isAnimating)
            {
                // Check if still on this page
                if (!_isAnimating || Navigation.NavigationStack.LastOrDefault() != this)
                    break;

                // Rotate the loading ring
                await LoadingRing.RotateTo(360, 1200, Easing.Linear);
                LoadingRing.Rotation = 0;

                // Animate the dot around the ring
                await LoadingDot.RotateTo(360, 1200, Easing.Linear);
                LoadingDot.Rotation = 0;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Loading animation error: {ex.Message}");
        }
    }

    private async Task InitializeAppAsync()
    {
        try
        {
            Debug.WriteLine("[SplashScreen] Starting initialization...");
            
            // Update status
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                StatusLabel.Text = "Checking authentication...";
            });

            var authService = AuthenticationService.Instance;
            var isAuthenticated = await authService.IsAuthenticatedAsync();

            Debug.WriteLine($"[SplashScreen] Authentication state: {isAuthenticated}");

            if (isAuthenticated)
            {
                // Update status
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    StatusLabel.Text = "Loading your data...";
                });

                var userId = await authService.GetUserIdAsync();
                if (userId.HasValue)
                {
                    Debug.WriteLine($"[SplashScreen] Loading data for user: {userId}");
                    await LoadUserDataAsync(userId.Value);
                }
            }

            // Update status
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                StatusLabel.Text = "Getting ready...";
            });

            Debug.WriteLine("[SplashScreen] Initialization complete");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Initialization error: {ex.Message}");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                StatusLabel.Text = "Starting app...";
            });
        }
    }

    private async Task LoadUserDataAsync(Guid userId)
    {
        try
        {
            await WarrantyRepository.LoadUserWarrantiesAsync(userId);
            Debug.WriteLine($"[SplashScreen] Loaded {WarrantyRepository.Warranties.Count} warranties");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Error loading warranties: {ex.Message}");
        }
    }

    private async Task NavigateToMainApp()
    {
        try
        {
            _isAnimating = false; // Stop animations

            // Fade out animation (faster)
            await Task.WhenAll(
                MainContent.FadeTo(0, 300, Easing.CubicIn),
                VersionLabel.FadeTo(0, 300, Easing.CubicIn)
            );

            var authService = AuthenticationService.Instance;
            var isAuthenticated = await authService.IsAuthenticatedAsync();

            // Navigate to appropriate page
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (isAuthenticated)
                {
                    Debug.WriteLine("[SplashScreen] Navigating to main app");
                    Application.Current!.MainPage = new AppShell();
                }
                else
                {
                    Debug.WriteLine("[SplashScreen] Navigating to login page");
                    Application.Current!.MainPage = new Auth.LoginPage();
                }
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Navigation error: {ex.Message}");
            // On error, go to login page to be safe
            Application.Current!.MainPage = new Auth.LoginPage();
        }
    }
}
