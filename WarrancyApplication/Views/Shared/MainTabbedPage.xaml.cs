using WarrancyApplication.Services;
using WarrancyApplication.Views.Auth;

namespace WarrancyApplication.Views.Shared
{
    public partial class MainTabbedPage : TabbedPage
    {
        private bool _reauthDialogShowing;
        private readonly LocalizationService _loc = LocalizationService.Instance;

        public MainTabbedPage()
        {
            InitializeComponent();

            // Reset the auth-required notification flag when a new tabbed page is created
            // (fresh session after login, or app restart)
            BaseApiClient.ResetAuthRequiredNotification();

            AuthenticationService.Instance.AuthRequired += OnAuthRequired;

            _loc.LanguageChanged += ApplyLocalization;
            ApplyLocalization();
        }

        private void ApplyLocalization()
        {
            if (Children.Count >= 4)
            {
                Children[0].Title = _loc["Tab_Home"];
                Children[1].Title = _loc["Tab_AllItems"];
                Children[2].Title = _loc["Tab_Inbox"];
                Children[3].Title = _loc["Tab_Profile"];
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            // Unsubscribe to avoid leaking event handlers when navigating away
            AuthenticationService.Instance.AuthRequired -= OnAuthRequired;
        }

        private async void OnAuthRequired(object? sender, EventArgs e)
        {
            if (_reauthDialogShowing)
                return;

            _reauthDialogShowing = true;

            try
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    var dialog = new ReauthRequiredDialog();

                    // MainTabbedPage sits at the root (Application.Current.MainPage),
                    // so push the dialog as a modal on the current page's Navigation.
                    await Navigation.PushModalAsync(dialog);
                    await dialog.ShowAsync(); // Wait for user to tap "Sign In Again"
                    await Navigation.PopModalAsync();

                    // Navigate to login page for re-authentication
                    BaseApiClient.ResetAuthRequiredNotification();
                    Application.Current!.MainPage = new LoginPage();
                });
            }
            finally
            {
                _reauthDialogShowing = false;
            }
        }
    }
}
