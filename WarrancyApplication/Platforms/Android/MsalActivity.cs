using Android.App;
using Android.Content;
using Android.Content.PM;

namespace WarrancyApplication.Platforms.Android;

/// <summary>
/// Activity that handles the OAuth2 redirect callback from the system browser.
/// MAUI's WebAuthenticator uses this to receive the authorization code from Google.
/// </summary>
[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "com.googleusercontent.apps.322986091117-2v138pd6qqoko2vm8plkut3rtjadfbo8",
    DataPath   = "/oauth2callback")]
public class WebAuthenticatorCallbackActivity : Microsoft.Maui.Authentication.WebAuthenticatorCallbackActivity
{
}
