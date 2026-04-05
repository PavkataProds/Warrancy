using Android.App;
using Android.Content;
using Android.Media;
using Firebase.Messaging;
using System.Diagnostics;
using WarrancyApplication.Services;

namespace WarrancyApplication.Platforms.Android.Services;

[Service(Exported = true)]
[IntentFilter(new[] { "com.google.firebase.MESSAGING_EVENT" })]
public class FirebaseMsgService : FirebaseMessagingService
{
    /// <summary>
    /// Called when the FCM token is created or rotated.
    /// Registers the new token with the Warrancy backend.
    /// </summary>
    public override void OnNewToken(string token)
    {
        base.OnNewToken(token);
        Debug.WriteLine($"[FCM] New token received: {token[..Math.Min(20, token.Length)]}...");

        // Fire-and-forget registration; errors are logged inside the service
        Task.Run(async () =>
        {
            try
            {
                await PushRegistrationService.Instance.RegisterTokenAsync("fcm", token);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[FCM] Error registering new token: {ex.Message}");
            }
        });
    }

    /// <summary>
    /// Called when a push message arrives while the app is in the foreground.
    /// Shows a local notification so the user still sees it.
    /// </summary>
    public override void OnMessageReceived(RemoteMessage message)
    {
        base.OnMessageReceived(message);

        var title = message.GetNotification()?.Title ?? "Warrancy";
        var body = message.GetNotification()?.Body ?? "";

        Debug.WriteLine($"[FCM] Message received � title: {title}, body: {body}");

        ShowLocalNotification(title, body, message.Data);
    }

    private void ShowLocalNotification(string title, string body, IDictionary<string, string> data)
    {
        const string channelId = "warrancy_notifications";
        const int notificationId = 1001;

        var notificationManager = (NotificationManager?)GetSystemService(NotificationService);
        if (notificationManager == null) return;

        // Create notification channel (required for Android 8.0+)
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var channel = new NotificationChannel(channelId, "Warrancy Notifications", NotificationImportance.High)
            {
                Description = "Notifications from Warrancy about expiring documents"
            };
            channel.EnableVibration(true);
            channel.SetSound(global::Android.Provider.Settings.System.DefaultNotificationUri,
                new AudioAttributes.Builder()
                    .SetUsage(AudioUsageKind.Notification)!
                    .SetContentType(AudioContentType.Sonification)!
                    .Build());
            notificationManager.CreateNotificationChannel(channel);
        }

        // Build an intent that opens the app when the notification is tapped
        var intent = new Intent(this, typeof(MainActivity));
        intent.AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        intent.PutExtra("fromPush", true);

        if (data.TryGetValue("notificationId", out var notifId))
            intent.PutExtra("notificationId", notifId);

        var pendingIntent = PendingIntent.GetActivity(
            this, 0, intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var notification = new Notification.Builder(this, channelId)
            .SetContentTitle(title)
            .SetContentText(body)
            .SetSmallIcon(Resource.Mipmap.appicon)
            .SetAutoCancel(true)
            .SetContentIntent(pendingIntent)
            .SetDefaults(NotificationDefaults.Sound | NotificationDefaults.Vibrate)
            .Build();

        notificationManager.Notify(new Random().Next(int.MinValue, int.MaxValue), notification);
    }
}
