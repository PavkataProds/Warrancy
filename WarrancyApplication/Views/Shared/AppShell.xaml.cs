using WarrancyApplication.Services;
using WarrancyApplication.Views.Auth;
using WarrancyApplication.Views.Add;
using WarrancyApplication.Views.Edit;
using WarrancyApplication.Views.Main;
using WarrancyApplication.Views.Templates;

namespace WarrancyApplication.Views.Shared
{
    public partial class AppShell : Shell
    {
        private bool _reauthDialogShowing;
        private readonly LocalizationService _loc = LocalizationService.Instance;
        private bool _badgeInitialized;

        public AppShell()
        {
            InitializeComponent();
            RegisterRoutes();
            BaseApiClient.ResetAuthRequiredNotification();
            AuthenticationService.Instance.AuthRequired += OnAuthRequired;
            _loc.LanguageChanged += ApplyLocalization;
            InboxPage.UnreadCountChanged += UpdateInboxTabBadge;
            Navigated += OnShellNavigated;
            ApplyLocalization();
        }

        private async void OnShellNavigated(object? sender, ShellNavigatedEventArgs e)
        {
            if (_badgeInitialized) return;
            _badgeInitialized = true;
            await LoadInitialBadgeCountAsync();
        }

        private async Task LoadInitialBadgeCountAsync()
        {
            try
            {
                if (!await AuthenticationService.Instance.IsAuthenticatedAsync()) return;
                var userId = await AuthenticationService.Instance.GetUserIdAsync();
                if (!userId.HasValue) return;
                var count = await new NotificationApiClient().GetUnreadCountAsync(userId.Value);
                UpdateInboxTabBadge(count);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AppShell] Badge init failed: {ex.Message}");
            }
        }

        private void UpdateInboxTabBadge(int count)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
#if IOS
                var tabBar = FindNativeTabBar();
                if (tabBar == null)
                {
                    // Tab bar view not in hierarchy yet — retry once after a short delay
                    await Task.Delay(600);
                    tabBar = FindNativeTabBar();
                }

                if (tabBar?.Items?.Length > 2)
                {
                    // Empty string = plain red dot, null = no badge
                    tabBar.Items[2].BadgeValue = count > 0 ? "" : null;
                    System.Diagnostics.Debug.WriteLine($"[AppShell] Inbox badge → {count}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[AppShell] Badge FAILED — tabBar={tabBar?.GetType().Name ?? "null"}, " +
                        $"items={tabBar?.Items?.Length.ToString() ?? "null"}");
                }
#elif ANDROID
                Google.Android.Material.BottomNavigation.BottomNavigationView? bottomNav = null;
                for (int attempt = 0; attempt < 3 && bottomNav == null; attempt++)
                {
                    if (attempt > 0) await Task.Delay(400);
                    var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
                    if (activity?.Window?.DecorView is Android.Views.ViewGroup decorView)
                        bottomNav = FindBottomNavView(decorView);
                }

                if (bottomNav != null)
                {
                    var menu = bottomNav.Menu;
                    if (menu != null && menu.Size() > 2)
                    {
                        int itemId = menu.GetItem(2)!.ItemId;
                        if (count > 0)
                        {
                            var badge = bottomNav.GetOrCreateBadge(itemId);
                            badge.IsVisible = true;
                        }
                        else
                        {
                            bottomNav.RemoveBadge(itemId);
                        }
                        System.Diagnostics.Debug.WriteLine($"[AppShell] Android inbox badge → {count}");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[AppShell] Android badge FAILED — BottomNavigationView not found");
                }
#endif
            });
        }

#if IOS
        /// <summary>
        /// Scans the UIView tree of every window to find the UITabBar.
        /// This is more reliable than searching the VC hierarchy for UITabBarController.
        /// </summary>
        private static UIKit.UITabBar? FindNativeTabBar()
        {
            foreach (var scene in UIKit.UIApplication.SharedApplication
                         .ConnectedScenes.OfType<UIKit.UIWindowScene>())
            {
                foreach (var win in scene.Windows)
                {
                    var found = FindTabBarInView(win);
                    if (found != null) return found;
                }
            }
            return null;
        }

        private static UIKit.UITabBar? FindTabBarInView(UIKit.UIView? view, int depth = 0)
        {
            if (view == null || depth > 20) return null;
            if (view is UIKit.UITabBar tb) return tb;
            foreach (var sub in view.Subviews)
            {
                var found = FindTabBarInView(sub, depth + 1);
                if (found != null) return found;
            }
            return null;
        }
#elif ANDROID
        private static Google.Android.Material.BottomNavigation.BottomNavigationView? FindBottomNavView(Android.Views.View? view, int depth = 0)
        {
            if (view == null || depth > 20) return null;
            if (view is Google.Android.Material.BottomNavigation.BottomNavigationView bnv) return bnv;
            if (view is Android.Views.ViewGroup vg)
            {
                for (int i = 0; i < vg.ChildCount; i++)
                {
                    var found = FindBottomNavView(vg.GetChildAt(i), depth + 1);
                    if (found != null) return found;
                }
            }
            return null;
        }
#endif

        private void ApplyLocalization()
        {
            HomeTab.Title = _loc["Tab_Home"];
            AllItemsTab.Title = _loc["Tab_AllItems"];
            InboxTab.Title = _loc["Tab_Inbox"];
            ProfileTab.Title = _loc["Tab_Profile"];
        }

        private void RegisterRoutes()
        {
            Routing.RegisterRoute("TemplateList", typeof(TemplateListPage));
            Routing.RegisterRoute("TemplateBuilder", typeof(TemplateBuilderPage));
            Routing.RegisterRoute("AddTemplatedDocument", typeof(AddTemplatedDocumentPage));
            Routing.RegisterRoute("EditTemplatedDocument", typeof(EditTemplatedDocumentPage));
            Routing.RegisterRoute("NotificationPreferences", typeof(Views.Settings.NotificationPreferencesPage));
            Routing.RegisterRoute("SubscriptionTest", typeof(Views.Settings.SubscriptionTestPage));
        }

        private async void OnAuthRequired(object? sender, EventArgs e)
        {
            if (_reauthDialogShowing)
                return;

            _reauthDialogShowing = true;

            try
            {
#if IOS || MACCATALYST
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
