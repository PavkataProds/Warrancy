using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;
using WarrancyApplication.Models;
using System.Diagnostics;

namespace WarrancyApplication.Views;

public partial class SplashScreenPage : ContentPage
{
    private const int MINIMUM_SPLASH_DURATION = 1500; // Minimum 1.5 seconds for smooth animations
    private bool _isAnimating = false;
    private bool _dataLoaded = false;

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

        // Start animations
        var animationTask = PlayAnimationsAsync();
        
        // Initialize app and ensure data is loaded
        var initTask = InitializeAppAsync();
        
        // Wait for both to complete
        await Task.WhenAll(animationTask, initTask);
        
        // Ensure data is fully loaded before navigation
        if (!_dataLoaded)
        {
            Debug.WriteLine("[SplashScreen] Waiting for data to load...");
            await Task.Delay(500); // Give extra time if needed
        }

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
                    
                    // Load all data and wait for completion
                    await LoadUserDataAsync(userId.Value);
                    
                    // Add extra delay to ensure repositories are populated
                    await Task.Delay(200);
                    
                    _dataLoaded = true;
                    Debug.WriteLine("[SplashScreen] All data loaded successfully");
                }
            }
            else
            {
                _dataLoaded = true; // No data to load for unauthenticated users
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
            _dataLoaded = true; // Continue anyway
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
            // Load all document types in parallel
            await Task.WhenAll(
                WarrantyRepository.LoadUserWarrantiesAsync(userId),
                ContractRepository.LoadUserContractsAsync(userId),
                InvoiceRepository.LoadUserInvoicesAsync(userId),
                CertificateRepository.LoadUserCertificatesAsync(userId)
            );
            
            Debug.WriteLine($"[SplashScreen] Loaded warranties: {WarrantyRepository.Warranties.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded contracts: {ContractRepository.Contracts.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded invoices: {InvoiceRepository.Invoices.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded certificates: {CertificateRepository.Certificates.Count}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Error loading data: {ex.Message}");
        }
    }

    private async Task NavigateToMainApp()
    {
        try
        {
            _isAnimating = false; // Stop animation loops

            // Cancel any in-flight animations on all animated views to prevent
            // EXC_BAD_ACCESS on iOS when the native views are deallocated after
            // MainPage is replaced.
            try
            {
                this.AbortAnimation("BackgroundCircles");
                Circle1?.CancelAnimations();
                Circle2?.CancelAnimations();
                LoadingRing?.CancelAnimations();
                LoadingDot?.CancelAnimations();
                MainContent?.CancelAnimations();
                VersionLabel?.CancelAnimations();
            }
            catch { /* best-effort cleanup */ }

            // Small delay to let animation cancellations settle
            await Task.Delay(50);

            // Fade out animation (faster)
            try
            {
                await Task.WhenAll(
                    MainContent.FadeTo(0, 300, Easing.CubicIn),
                    VersionLabel.FadeTo(0, 300, Easing.CubicIn)
                );
            }
            catch { /* views may already be gone */ }

            var authService = AuthenticationService.Instance;
            var isAuthenticated = await authService.IsAuthenticatedAsync();

            // Navigate to appropriate page
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (isAuthenticated)
                {
                    Debug.WriteLine("[SplashScreen] Navigating to main app");
                    // Use MainTabbedPage instead of AppShell - Shell is broken on .NET 9 iOS
                    // See SHELL_BUG_NET9_IOS.md for details
                    Application.Current!.MainPage = new MainTabbedPage();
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
            // On error, go to login page to be safe — must be on main thread
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Application.Current!.MainPage = new Auth.LoginPage();
            });
        }
    }
}
