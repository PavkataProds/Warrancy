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
                    var result = await dialog.ShowAsync();
                    await Navigation.PopModalAsync();

                    if (result == ReauthDialogResult.SignOut)
                    {
                        await AuthenticationService.Instance.SignOutAsync();
                    }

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
