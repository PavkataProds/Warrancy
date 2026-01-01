using System.Threading.Tasks;

namespace WarrancyApplication.Views.Shared;

public partial class ReauthRequiredDialog : ContentPage
{
    private TaskCompletionSource<ReauthDialogResult> _tcs;

    public ReauthRequiredDialog()
    {
        InitializeComponent();
        _tcs = new TaskCompletionSource<ReauthDialogResult>();
    }

    public async Task<ReauthDialogResult> ShowAsync()
    {
        _tcs = new TaskCompletionSource<ReauthDialogResult>();
        await AnimateDialogIn();
        return await _tcs.Task;
    }

    private async Task AnimateDialogIn()
    {
        DialogBorder.Scale = 0.9;
        DialogBorder.Opacity = 0;

        await Task.WhenAll(
            DialogBorder.ScaleTo(1, 200, Easing.CubicOut),
            DialogBorder.FadeTo(1, 150, Easing.CubicOut)
        );
    }

    private async Task AnimateDialogOut()
    {
        await Task.WhenAll(
            DialogBorder.ScaleTo(0.95, 150, Easing.CubicIn),
            DialogBorder.FadeTo(0, 150, Easing.CubicIn)
        );
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        await AnimateDialogOut();
        _tcs.TrySetResult(ReauthDialogResult.SignIn);
    }

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
        await AnimateDialogOut();
        _tcs.TrySetResult(ReauthDialogResult.SignOut);
    }
}

public enum ReauthDialogResult
{
    SignIn,
    SignOut
}
