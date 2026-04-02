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
#if IOS || MACCATALYST
                // Use native iOS alert for session expired
                await ReauthRequiredDialog.ShowNativeAsync();

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    BaseApiClient.ResetAuthRequiredNotification();
                    Application.Current!.MainPage = new LoginPage();
                });
#else
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    var dialog = new ReauthRequiredDialog();
                    await Navigation.PushModalAsync(dialog);
                    await dialog.ShowAsync();
                    await Navigation.PopModalAsync();

                    BaseApiClient.ResetAuthRequiredNotification();
                    Application.Current!.MainPage = new LoginPage();
                });
#endif
            }
            finally
            {
                _reauthDialogShowing = false;
            }
        }
    }
}
