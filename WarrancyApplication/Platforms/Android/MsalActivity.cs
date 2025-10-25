using Android.App;
using Android.Content;
using Microsoft.Identity.Client;

namespace WarrancyApplication.Platforms.Android;

/// <summary>
/// Activity to handle MSAL authentication callbacks on Android
/// This is required for the browser-based authentication flow
/// </summary>
[Activity(Exported = true)]
[IntentFilter(new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryBrowsable, Intent.CategoryDefault },
    DataHost = "auth",
    DataScheme = "msal5c02cf35-c085-4edb-97f7-4983ab33d55d")]
public class MsalActivity : BrowserTabActivity
{
    // This activity is automatically used by MSAL to handle authentication callbacks
    // No additional code is needed - MSAL will handle everything
}
