using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Gms.Tasks;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Firebase.Messaging;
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

            // Set the window background to the app's dark color so that
            // returning from camera/gallery activities doesn't flash white.
            Window?.SetBackgroundDrawable(
                new Android.Graphics.Drawables.ColorDrawable(
                    Android.Graphics.Color.ParseColor("#0a0e1a")));

            // Set parent window for MSAL authentication
            EntraConfig.ParentWindow = this;

            // Android 13+ (API 33) requires runtime permission for POST_NOTIFICATIONS
            RequestNotificationPermission();

            // Create the notification channel early so the system is ready
            CreateNotificationChannel();

            // Explicitly fetch the FCM token on every app start.
            // OnNewToken() only fires on first install or token rotation,
            // so we must also proactively fetch it here.
            FetchFcmToken();
        }

        private void FetchFcmToken()
        {
            FirebaseMessaging.Instance.GetToken()
                .AddOnCompleteListener(new TokenCompleteListener());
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

    /// <summary>
    /// Listener that receives the FCM token from FirebaseMessaging.Instance.GetToken().
    /// </summary>
    internal class TokenCompleteListener : Java.Lang.Object, IOnCompleteListener
    {
        public void OnComplete(Android.Gms.Tasks.Task task)
        {
            if (!task.IsSuccessful || task.Result == null)
            {
                Debug.WriteLine($"[FCM] GetToken() failed: {task.Exception?.Message}");
                return;
            }

            var token = task.Result.ToString();
            Debug.WriteLine($"[FCM] Token fetched on startup: {token[..Math.Min(20, token.Length)]}...");

            System.Threading.Tasks.Task.Run(async () =>
            {
                try
                {
                    await PushRegistrationService.Instance.RegisterTokenAsync("fcm", token);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[FCM] Error registering token on startup: {ex.Message}");
                }
            });
        }
    }
}
