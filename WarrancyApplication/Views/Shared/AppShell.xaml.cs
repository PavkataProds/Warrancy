using WarrancyApplication.Services;
using WarrancyApplication.Views.Auth;

namespace WarrancyApplication.Views.Shared
{
    public partial class AppShell : Shell
    {
        private bool _reauthDialogShowing;

        public AppShell()
        {
            InitializeComponent();

            // Reset the auth-required notification flag when a new shell is created
            // (fresh session after login, or app restart)
            BaseApiClient.ResetAuthRequiredNotification();

            AuthenticationService.Instance.AuthRequired += OnAuthRequired;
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
                    await Navigation.PushModalAsync(dialog);
                    await dialog.ShowAsync(); // User acknowledged - just wait for them to tap
                    await Navigation.PopModalAsync();

                    // Always navigate to login page for re-authentication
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
