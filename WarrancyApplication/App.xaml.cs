using WarrancyApplication.Views.Shared;
using WarrancyApplication.Services;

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
            return window;
        }
    }
}
