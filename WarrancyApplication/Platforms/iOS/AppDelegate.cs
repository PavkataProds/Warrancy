using Foundation;
using UIKit;
using UserNotifications;
using Microsoft.Identity.Client;
using System.Diagnostics;
using WarrancyApplication.Services;

namespace WarrancyApplication
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate, IUNUserNotificationCenterDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
        {
            var result = base.FinishedLaunching(application, launchOptions);

            // Set ourselves as the notification delegate so we can handle foreground notifications
            UNUserNotificationCenter.Current.Delegate = this;

            // Request notification permission, then register for remote notifications
            UNUserNotificationCenter.Current.RequestAuthorization(
                UNAuthorizationOptions.Alert | UNAuthorizationOptions.Badge | UNAuthorizationOptions.Sound,
                (granted, error) =>
                {
                    Debug.WriteLine($"[APNs] Notification permission granted: {granted}");
                    if (granted)
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            UIApplication.SharedApplication.RegisterForRemoteNotifications();
                        });
                    }
                });

            return result;
        }

        /// <summary>
        /// Called when APNs successfully assigns a device token.
        /// </summary>
        [Export("application:didRegisterForRemoteNotificationsWithDeviceToken:")]
        public void RegisteredForRemoteNotifications(UIApplication application, NSData deviceToken)
        {
            var token = DeviceTokenToString(deviceToken);
            Debug.WriteLine($"[APNs] Device token received: {token[..Math.Min(20, token.Length)]}...");

            Task.Run(async () =>
            {
                try
                {
                    await PushRegistrationService.Instance.RegisterTokenAsync("apns", token);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[APNs] Error registering token: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Called when APNs registration fails.
        /// </summary>
        [Export("application:didFailToRegisterForRemoteNotificationsWithError:")]
        public void FailedToRegisterForRemoteNotifications(UIApplication application, NSError error)
        {
            Debug.WriteLine($"[APNs] Failed to register: {error.LocalizedDescription}");
        }

        /// <summary>
        /// Called when a remote notification arrives while the app is in the foreground.
        /// </summary>
        [Export("userNotificationCenter:willPresentNotification:withCompletionHandler:")]
        public void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification, Action<UNNotificationPresentationOptions> completionHandler)
        {
            // Show banner + sound even when the app is in the foreground
            completionHandler(UNNotificationPresentationOptions.Banner | UNNotificationPresentationOptions.Sound | UNNotificationPresentationOptions.Badge);
        }

        /// <summary>
        /// Called when the user taps on a notification.
        /// </summary>
        [Export("userNotificationCenter:didReceiveNotificationResponse:withCompletionHandler:")]
        public void DidReceiveNotificationResponse(UNUserNotificationCenter center, UNNotificationResponse response, Action completionHandler)
        {
            Debug.WriteLine("[APNs] User tapped notification");
            // Future: navigate to InboxPage based on notification data
            completionHandler();
        }

        // Handle MSAL redirect callback from Entra authentication
        public override bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options)
        {
            // Let MSAL handle the authentication callback
            if (AuthenticationContinuationHelper.IsBrokerResponse(null))
            {
                AuthenticationContinuationHelper.SetBrokerContinuationEventArgs(url);
                return true;
            }
            
            AuthenticationContinuationHelper.SetAuthenticationContinuationEventArgs(url);
            return true;
        }

        /// <summary>
        /// Converts the binary APNs device token into a hex string.
        /// </summary>
        private static string DeviceTokenToString(NSData deviceToken)
        {
            var bytes = new byte[deviceToken.Length];
            System.Runtime.InteropServices.Marshal.Copy(deviceToken.Bytes, bytes, 0, (int)deviceToken.Length);
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }
    }
}
