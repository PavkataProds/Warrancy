namespace WarrancyApplication.Services;

/// <summary>
/// Handles photo/camera permission checks at point-of-use.
/// - If NotDetermined: the OS native sheet (Limited / All Photos / Don't Allow) appears
///   automatically when the picker is invoked — no early request needed.
/// - If Denied: shows an alert every time, offering a shortcut to Settings.
/// - If Limited: the OS restricted photo picker is shown automatically by MediaPicker.
/// </summary>
public static class PhotoPermissionHelper
{
    public static async Task<bool> CheckCameraPermissionAsync(Page page)
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();

        if (status == PermissionStatus.Granted)
            return true;

        if (status == PermissionStatus.Denied)
        {
            var loc = LocalizationService.Instance;
            var open = await page.DisplayAlert(
                loc["Perm_CameraDenied_Title"],
                loc["Perm_CameraDenied_Msg"],
                loc["Alert_OpenSettings"],
                loc["Alert_Cancel"]);
            if (open)
                AppInfo.Current.ShowSettingsUI();
            return false;
        }

        // NotDetermined / Restricted — let the OS handle the dialog when the picker fires
        return true;
    }

    public static async Task<bool> CheckPhotoPermissionAsync(Page page)
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Photos>();

        if (status == PermissionStatus.Granted || status == PermissionStatus.Limited)
            return true;

        if (status == PermissionStatus.Denied)
        {
            var loc = LocalizationService.Instance;
            var open = await page.DisplayAlert(
                loc["Perm_PhotosDenied_Title"],
                loc["Perm_PhotosDenied_Msg"],
                loc["Alert_OpenSettings"],
                loc["Alert_Cancel"]);
            if (open)
                AppInfo.Current.ShowSettingsUI();
            return false;
        }

        // NotDetermined — the OS native sheet (Limited / All Photos / Don't Allow) will
        // appear automatically when MediaPicker.PickPhotoAsync() is called.
        return true;
    }
}
