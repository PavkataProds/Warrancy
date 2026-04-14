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
            // refresh backend tokens to keep the session alive.
            // With backend-issued tokens (365-day refresh token lifetime), this is
            // no longer dependent on CIAM's 24-hour inactivity window.
            window.Resumed += async (s, e) =>
            {
                try
                {
                    var auth = AuthenticationService.Instance;
                    if (await auth.IsAuthenticatedAsync())
                    {
                        Debug.WriteLine("[App] Resumed — refreshing backend token");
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
