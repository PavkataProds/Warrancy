using WarrancyApplication.Services;
using WarrancyApplication.Views.Auth;
using WarrancyApplication.Views.Add;
using WarrancyApplication.Views.Edit;
using WarrancyApplication.Views.Templates;

namespace WarrancyApplication.Views.Shared
{
    public partial class AppShell : Shell
    {
        private bool _reauthDialogShowing;
        private readonly LocalizationService _loc = LocalizationService.Instance;

        public AppShell()
        {
            InitializeComponent();

            // Register routes for navigation
            RegisterRoutes();

            // Reset the auth-required notification flag when a new shell is created
            // (fresh session after login, or app restart)
            BaseApiClient.ResetAuthRequiredNotification();

            AuthenticationService.Instance.AuthRequired += OnAuthRequired;
            _loc.LanguageChanged += ApplyLocalization;
            ApplyLocalization();
        }

        private void ApplyLocalization()
        {
            HomeTab.Title = _loc["Tab_Home"];
            AllItemsTab.Title = _loc["Tab_AllItems"];
            InboxTab.Title = _loc["Tab_Inbox"];
            ProfileTab.Title = _loc["Tab_Profile"];
        }

        private void RegisterRoutes()
        {
            // Template routes
            Routing.RegisterRoute("TemplateList", typeof(TemplateListPage));
            Routing.RegisterRoute("TemplateBuilder", typeof(TemplateBuilderPage));
            Routing.RegisterRoute("AddTemplatedDocument", typeof(AddTemplatedDocumentPage));
            Routing.RegisterRoute("EditTemplatedDocument", typeof(EditTemplatedDocumentPage));
            
            // Settings routes
            Routing.RegisterRoute("NotificationPreferences", typeof(Views.Settings.NotificationPreferencesPage));
            
            // Test/Debug routes
            Routing.RegisterRoute("SubscriptionTest", typeof(Views.Settings.SubscriptionTestPage));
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
