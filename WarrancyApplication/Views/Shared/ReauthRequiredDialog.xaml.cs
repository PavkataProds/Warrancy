using System.Threading.Tasks;

namespace WarrancyApplication.Views.Shared;

public partial class ReauthRequiredDialog : ContentPage
{
    private TaskCompletionSource<bool> _tcs;
    private double _startY;
    private const double SwipeThreshold = 100;

    public ReauthRequiredDialog()
    {
        InitializeComponent();
        _tcs = new TaskCompletionSource<bool>();
        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        SheetBorder.TranslationY = 600;
        await SheetBorder.TranslateTo(0, 0, 350, Easing.CubicOut);
    }

    public async Task<bool> ShowAsync()
    {
        _tcs = new TaskCompletionSource<bool>();
        return await _tcs.Task;
    }

    /// <summary>
    /// Shows a native iOS alert for session expired, bypassing the MAUI modal.
    /// Returns true when the user taps "Sign In Again".
    /// </summary>
    public static async Task<bool> ShowNativeAsync()
    {
#if IOS || MACCATALYST
        var tcs = new TaskCompletionSource<bool>();

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            var alert = UIKit.UIAlertController.Create(
                "Session Expired",
                "Your session has expired. Please sign in again to continue accessing your documents securely.",
                UIKit.UIAlertControllerStyle.Alert);

            alert.AddAction(UIKit.UIAlertAction.Create("Sign In Again", UIKit.UIAlertActionStyle.Default, _ =>
            {
                tcs.TrySetResult(true);
            }));

            Platform.GetCurrentUIViewController()?.PresentViewController(alert, animated: true, completionHandler: null);
        });

        return await tcs.Task;
#else
        // Fallback: use the existing MAUI dialog on non-iOS platforms
        return await Task.FromResult(false);
#endif
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _startY = SheetBorder.TranslationY;
                break;

            case GestureStatus.Running:
                var newY = _startY + e.TotalY;
                if (newY > 0)
                    SheetBorder.TranslationY = newY;
                break;

            case GestureStatus.Completed:
                if (SheetBorder.TranslationY > SwipeThreshold)
                    _ = DismissAndSign();
                else
                    _ = SheetBorder.TranslateTo(0, 0, 200, Easing.SpringOut);
                break;
        }
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        await SheetBorder.TranslateTo(0, 600, 300, Easing.CubicIn);
        _tcs.TrySetResult(true);
    }

    private async Task DismissAndSign()
    {
        await SheetBorder.TranslateTo(0, 600, 300, Easing.CubicIn);
        _tcs.TrySetResult(true);
    }
}
