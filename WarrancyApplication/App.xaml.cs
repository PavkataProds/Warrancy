using WarrancyApplication.Views.Shared;

namespace WarrancyApplication
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            
            // Force dark theme consistently
            SetDarkTheme();
            
            LoadWarranties();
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

        private async void LoadWarranties()
        {
            // TODO: Replace this with actual user ID from your authentication system
            var userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
            await WarrantyRepository.LoadUserWarrantiesAsync(userId);
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new AppShell());
            
            // Set window title and properties
            window.Title = "Warrancy - Warranty Management";
            
            return window;
        }
    }
}