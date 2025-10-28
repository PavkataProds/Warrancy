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
            // Check authentication state and show appropriate page
            var window = new Window(new NavigationPage(new LoadingPage()));
            
            // Set window title and properties
            window.Title = "Warrancy - Warranty Management";
            
            return window;
        }
    }

    // Temporary loading page to check authentication
    public class LoadingPage : ContentPage
    {
        public LoadingPage()
        {
            BackgroundColor = Color.FromArgb("#0f172a");
            
            Content = new VerticalStackLayout
            {
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                Spacing = 20,
                Children =
                {
                    new Label
                    {
                        Text = "📄",
                        FontSize = 72,
                        HorizontalOptions = LayoutOptions.Center
                    },
                    new Label
                    {
                        Text = "Warrancy",
                        FontSize = 32,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Colors.White,
                        HorizontalOptions = LayoutOptions.Center
                    },
                    new ActivityIndicator
                    {
                        IsRunning = true,
                        Color = Color.FromArgb("#3b82f6"),
                        WidthRequest = 40,
                        HeightRequest = 40,
                        HorizontalOptions = LayoutOptions.Center
                    }
                }
            };

            // Check authentication when page appears
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object? sender, EventArgs e)
        {
            try
            {
                Debug.WriteLine("[App] Checking authentication state...");
                
                // Small delay for smooth transition
                await Task.Delay(500);

                var authService = AuthenticationService.Instance;
                var isAuthenticated = await authService.IsAuthenticatedAsync();

                Debug.WriteLine($"[App] Authentication state: {isAuthenticated}");

                if (isAuthenticated)
                {
                    // User is authenticated, load data and go to main app
                    var userId = await authService.GetUserIdAsync();
                    if (userId.HasValue)
                    {
                        Debug.WriteLine($"[App] Loading data for user: {userId}");
                        await LoadWarranties(userId.Value);
                    }

                    // Navigate to main app
                    Application.Current!.MainPage = new AppShell();
                }
                else
                {
                    // User is not authenticated, show login page
                    Debug.WriteLine("[App] Showing login page");
                    Application.Current!.MainPage = new Views.Auth.LoginPage();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[App] Error during startup: {ex.Message}");
                // On error, go to login page to be safe
                Application.Current!.MainPage = new Views.Auth.LoginPage();
            }
        }

        private async Task LoadWarranties(Guid userId)
        {
            try
            {
                await WarrantyRepository.LoadUserWarrantiesAsync(userId);
                Debug.WriteLine($"[App] Loaded {WarrantyRepository.Warranties.Count} warranties");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[App] Error loading warranties: {ex.Message}");
            }
        }
    }
}