using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Microsoft.Identity.Client;
using WarrancyApplication.Services;
using Debug = System.Diagnostics.Debug;

namespace WarrancyApplication
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        private const int NotificationPermissionRequestCode = 1100;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Set parent window for MSAL authentication
            EntraConfig.ParentWindow = this;

            // Android 13+ (API 33) requires runtime permission for POST_NOTIFICATIONS
            RequestNotificationPermission();

            // Create the notification channel early so the system is ready
            CreateNotificationChannel();
        }

        private void RequestNotificationPermission()
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                if (ContextCompat.CheckSelfPermission(this, Android.Manifest.Permission.PostNotifications)
                    != Permission.Granted)
                {
                    Debug.WriteLine("[MainActivity] Requesting POST_NOTIFICATIONS permission");
                    ActivityCompat.RequestPermissions(this,
                        new[] { Android.Manifest.Permission.PostNotifications },
                        NotificationPermissionRequestCode);
                }
                else
                {
                    Debug.WriteLine("[MainActivity] POST_NOTIFICATIONS permission already granted");
                }
            }
        }

        private void CreateNotificationChannel()
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var channel = new NotificationChannel(
                    "warrancy_notifications",
                    "Warrancy Notifications",
                    NotificationImportance.High)
                {
                    Description = "Notifications from Warrancy about expiring documents"
                };

                var manager = (NotificationManager?)GetSystemService(NotificationService);
                manager?.CreateNotificationChannel(channel);
                Debug.WriteLine("[MainActivity] Notification channel created");
            }
        }

        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

            if (requestCode == NotificationPermissionRequestCode)
            {
                if (grantResults.Length > 0 && grantResults[0] == Permission.Granted)
                {
                    Debug.WriteLine("[MainActivity] POST_NOTIFICATIONS permission granted by user");
                }
                else
                {
                    Debug.WriteLine("[MainActivity] POST_NOTIFICATIONS permission denied by user");
                }
            }
        }

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);

            // Pass the activity result to MSAL
            AuthenticationContinuationHelper.SetAuthenticationContinuationEventArgs(requestCode, resultCode, data);
        }
    }
}
