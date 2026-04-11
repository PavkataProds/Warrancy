using WarrancyApplication.Views.Shared;
using WarrancyApplication.Services;
using System.Diagnostics;

namespace WarrancyApplication
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            
            // Force dark theme consistently
            SetDarkTheme();
        }

        private void SetDarkTheme()
        {
            // Set the user app theme to dark
            UserAppTheme = AppTheme.Dark;
            
            // Override RequestedTheme for all platforms
            if (Current != null)
            {
                Current.UserAppTheme = AppTheme.Dark;
            }
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // Show the animated splash screen on startup
            var window = new Window(new Views.SplashScreenPage());
            window.Title = "Warrancy - Warranty Management";

            // Proactive token refresh: every time the app returns to the foreground,
            // silently refresh the access token. This keeps the server-side session
            // alive and prevents the refresh token from being rejected due to session
            // inactivity (CIAM defaults to 24-hour inactive window for non-persistent sessions).
            window.Resumed += async (s, e) =>
            {
                try
                {
                    var auth = AuthenticationService.Instance;
                    if (await auth.IsAuthenticatedAsync())
                    {
                        Debug.WriteLine("[App] Resumed — proactively refreshing token to keep session alive");
                        await auth.TryRefreshAccessTokenSilentlyAsync(forceServerRefresh: true);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[App] Resume token refresh error: {ex.Message}");
                }
            };

            return window;
        }
    }
}
