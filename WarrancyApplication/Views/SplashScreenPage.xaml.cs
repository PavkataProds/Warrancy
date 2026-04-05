using WarrancyApplication.Converters;
using WarrancyApplication.Models.Element;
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
    private Label[] _letterLabels = Array.Empty<Label>();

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
            // Cache letter labels
            _letterLabels = new[] { Letter0, Letter1, Letter2, Letter3, Letter4, Letter5, Letter6, Letter7 };

            // Start background circle animations (continuous)
            _ = AnimateBackgroundCirclesAsync();

            // Show main content immediately
            MainContent.Opacity = 1;

            // Phase 1: Logo entrance with glow
            // Fade in glow ring first
            _ = GlowRing.FadeTo(0.5, 600, Easing.CubicOut);

            // Logo scales up from small with a bounce
            await Task.WhenAll(
                LogoContainer.FadeTo(1, 400, Easing.CubicOut),
                LogoContainer.ScaleTo(1.15, 500, Easing.CubicOut)
            );
            await LogoContainer.ScaleTo(1.0, 200, Easing.CubicIn);

            // Phase 2: Pulse ring expands outward
            _ = AnimatePulseRingAsync();

            // Phase 3: Letter-by-letter typewriter animation for "Warrancy"
            foreach (var letter in _letterLabels)
            {
                _ = letter.FadeTo(1, 280, Easing.CubicOut);
                await Task.Delay(120);
            }

            // Shine pass: wave-like scale pulse sweeping left→right across all letters
            _ = PlayLetterShineAsync();

            // Slight delay then tagline
            await Task.Delay(100);
            await AppTagline.FadeTo(1, 350, Easing.CubicOut);

            // Phase 4: Show loading indicator and other elements
            await Task.WhenAll(
                LoadingContainer.FadeTo(1, 250, Easing.CubicOut),
                StatusLabel.FadeTo(1, 250, Easing.CubicOut),
                VersionLabel.FadeTo(1, 250, Easing.CubicOut)
            );

            // Start spinning animation for loading ring
            _ = SpinLoadingIndicatorAsync();

            // Start continuous logo glow pulsing
            _ = AnimateGlowPulseAsync();

            // Start logo gentle breathing pulse
            _ = AnimateLogoPulseAsync();

            // Ensure minimum splash duration for smooth experience
            await Task.Delay(MINIMUM_SPLASH_DURATION);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Animation error: {ex.Message}");
        }
    }

    private async Task AnimatePulseRingAsync()
    {
        try
        {
            while (_isAnimating)
            {
                if (!_isAnimating || Navigation.NavigationStack.LastOrDefault() != this)
                    break;

                // Reset both pulse rings at different phases for depth
                PulseRing.Scale = 0.85;
                PulseRing.Opacity = 0.7;
                PulseRing2.Scale = 0.75;
                PulseRing2.Opacity = 0.5;

                // Expand PulseRing
                _ = Task.WhenAll(
                    PulseRing.ScaleTo(1.35, 1600, Easing.CubicOut),
                    PulseRing.FadeTo(0, 1600, Easing.CubicIn)
                );

                // PulseRing2 starts slightly delayed for layered effect
                await Task.Delay(300);
                _ = Task.WhenAll(
                    PulseRing2.ScaleTo(1.45, 1400, Easing.CubicOut),
                    PulseRing2.FadeTo(0, 1400, Easing.CubicIn)
                );

                await Task.Delay(1000);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Pulse ring animation error: {ex.Message}");
        }
    }

    private async Task AnimateLogoPulseAsync()
    {
        try
        {
            while (_isAnimating)
            {
                if (!_isAnimating || Navigation.NavigationStack.LastOrDefault() != this)
                    break;

                // Gentle breathing pulse on the logo
                await LogoContainer.ScaleTo(1.07, 1000, Easing.SinInOut);
                await LogoContainer.ScaleTo(1.0, 1000, Easing.SinInOut);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Logo pulse animation error: {ex.Message}");
        }
    }

    /// <summary>
    /// One shine pass sweeping left→right, then repeats as a continuous wave pulse
    /// while the app initialises.
    /// </summary>
    private async Task PlayLetterShineAsync()
    {
        try
        {
            // Give letters a moment to fully settle at scale 1.0
            await Task.Delay(80);

            while (_isAnimating)
            {
                if (!_isAnimating || Navigation.NavigationStack.LastOrDefault() != this)
                    break;

                // Wave: briefly scale each letter up then back, left→right
                foreach (var letter in _letterLabels)
                {
                    if (!_isAnimating) break;
                    _ = letter.ScaleTo(1.18, 120, Easing.CubicOut);
                    await Task.Delay(60);
                    _ = letter.ScaleTo(1.0, 120, Easing.CubicIn);
                }

                // Pause between wave cycles
                await Task.Delay(1800);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Letter shine animation error: {ex.Message}");
        }
    }

    private async Task AnimateGlowPulseAsync()
    {
        try
        {
            while (_isAnimating)
            {
                if (!_isAnimating || Navigation.NavigationStack.LastOrDefault() != this)
                    break;

                await GlowRing.FadeTo(0.7, 1200, Easing.SinInOut);
                await GlowRing.FadeTo(0.3, 1200, Easing.SinInOut);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SplashScreen] Glow pulse animation error: {ex.Message}");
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
                    Circle2.ScaleTo(1.3, 2500, Easing.SinInOut),
                    Circle3.ScaleTo(1.4, 3000, Easing.SinInOut)
                );

                await Task.WhenAll(
                    Circle1.ScaleTo(1.0, 2000, Easing.SinInOut),
                    Circle2.ScaleTo(1.0, 2500, Easing.SinInOut),
                    Circle3.ScaleTo(1.0, 3000, Easing.SinInOut)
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
            var dots = new[] { Dot1, Dot2, Dot3 };

            while (_isAnimating)
            {
                if (!_isAnimating || Navigation.NavigationStack.LastOrDefault() != this)
                    break;

                for (int i = 0; i < dots.Length; i++)
                {
                    if (!_isAnimating) break;

                    var dot = dots[i];

                    // Pop up — scale + brighten simultaneously
                    await Task.WhenAll(
                        dot.FadeTo(1.0, 160, Easing.CubicOut),
                        dot.ScaleTo(2.0, 160, Easing.CubicOut)
                    );

                    // Bounce back down — fully awaited before next dot starts
                    await Task.WhenAll(
                        dot.FadeTo(0.25, 200, Easing.CubicIn),
                        dot.ScaleTo(1.0, 200, Easing.BounceOut)
                    );
                }

                await Task.Delay(80); // brief pause before next cycle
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
                    StatusLabel.Text = "Securing session...";
                });

                // CRITICAL: Refresh the token ONCE before any parallel data loads.
                // Without this, all 6 parallel API calls each trigger their own
                // MSAL AcquireTokenSilent → they serialise inside the SemaphoreSlim
                // but still add sequential latency. Doing it once up-front means
                // the token is fresh and every subsequent EnsureAuthenticatedAsync
                // call is a no-op (token age < 4 min).
                var refreshed = await authService.TryRefreshAccessTokenSilentlyAsync();

                if (!refreshed)
                {
                    // Refresh token is gone or expired (e.g. revoked, >90 days idle).
                    // Clear stale auth state so NavigateToMainApp sends the user to login.
                    Debug.WriteLine("[SplashScreen] Silent token refresh failed — redirecting to login");
                    await authService.ClearAuthenticationAsync();
                    _dataLoaded = true;
                    return;
                }

                // Fire-and-forget: silently re-verify any active store purchase so
                // that the backend ExpiresAt is extended after each auto-renewal.
                // This runs in parallel with data loading and never blocks startup.
                _ = StoreService.SyncSubscriptionWithBackendAsync(new SubscriptionApiClient());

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
            // Load ALL document types in parallel so downstream pages
            // (HomePage, AllItemsPage) can skip redundant API calls.
            await Task.WhenAll(
                WarrantyRepository.LoadUserWarrantiesAsync(userId),
                ContractRepository.LoadUserContractsAsync(userId),
                InvoiceRepository.LoadUserInvoicesAsync(userId),
                CertificateRepository.LoadUserCertificatesAsync(userId),
                SimpleFileDocumentRepository.LoadUserFileDocumentsAsync(userId),
                TemplatedDocumentRepository.LoadUserTemplatedDocumentsAsync(userId)
            );
            
            Debug.WriteLine($"[SplashScreen] Loaded warranties: {WarrantyRepository.Warranties.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded contracts: {ContractRepository.Contracts.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded invoices: {InvoiceRepository.Invoices.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded certificates: {CertificateRepository.Certificates.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded file documents: {SimpleFileDocumentRepository.FileDocuments.Count}");
            Debug.WriteLine($"[SplashScreen] Loaded templated documents: {TemplatedDocumentRepository.TemplatedDocuments.Count}");

            // Collect every image URL from all repositories and pre-warm the disk cache.
            // This runs fire-and-forget during the splash animations so all tabs show
            // images instantly — even on the very first launch.
            var imageUrls = new List<string?>();

            // Standard docs: images are ImageElement entries inside the Elements list
            imageUrls.AddRange(WarrantyRepository.Warranties
                .SelectMany(d => d.Elements.OfType<ImageElement>().Select(e => e.ImageUrl)));
            imageUrls.AddRange(ContractRepository.Contracts
                .SelectMany(d => d.Elements.OfType<ImageElement>().Select(e => e.ImageUrl)));
            imageUrls.AddRange(InvoiceRepository.Invoices
                .SelectMany(d => d.Elements.OfType<ImageElement>().Select(e => e.ImageUrl)));
            imageUrls.AddRange(CertificateRepository.Certificates
                .SelectMany(d => d.Elements.OfType<ImageElement>().Select(e => e.ImageUrl)));
            imageUrls.AddRange(SimpleFileDocumentRepository.FileDocuments
                .SelectMany(d => d.Elements.OfType<ImageElement>().Select(e => e.ImageUrl)));

            // Templated docs: images are string values inside the FieldValues dictionary
            imageUrls.AddRange(TemplatedDocumentRepository.TemplatedDocuments
                .SelectMany(d => d.FieldValues?.Values.OfType<string>() ?? Enumerable.Empty<string>()));

            _ = SasImageUrlConverter.PrewarmAsync(imageUrls);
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
                Circle3?.CancelAnimations();
                GlowRing?.CancelAnimations();
                PulseRing?.CancelAnimations();
                PulseRing2?.CancelAnimations();
                LogoContainer?.CancelAnimations();
                AppNameContainer?.CancelAnimations();
                foreach (var lbl in _letterLabels) lbl?.CancelAnimations();
                Dot1?.CancelAnimations();
                Dot2?.CancelAnimations();
                Dot3?.CancelAnimations();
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
#if ANDROID
                    // Use AppShell on Android — Shell renders the tab bar at the bottom
                    // via BottomNavigationView, which is the correct Android UX pattern.
                    Application.Current!.MainPage = new AppShell();
#else
                    // Use MainTabbedPage on iOS — Shell has a rendering bug on .NET 9 iOS.
                    // See SHELL_BUG_NET9_IOS.md for details.
                    Application.Current!.MainPage = new MainTabbedPage();
#endif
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
