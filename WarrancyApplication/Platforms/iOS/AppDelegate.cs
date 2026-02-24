using Foundation;
using UIKit;
using Microsoft.Identity.Client;

namespace WarrancyApplication
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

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
    }
}
