using System.Threading.Tasks;

namespace WarrancyApplication.Views.Shared;

public partial class ReauthRequiredDialog : ContentPage
{
    private TaskCompletionSource<bool> _tcs;

    public ReauthRequiredDialog()
    {
        InitializeComponent();
        _tcs = new TaskCompletionSource<bool>();
    }

    public async Task<bool> ShowAsync()
    {
        _tcs = new TaskCompletionSource<bool>();
        await AnimateDialogIn();
        return await _tcs.Task;
    }

    private async Task AnimateDialogIn()
    {
        DialogBorder.Scale = 0.9;
        DialogBorder.Opacity = 0;

        await Task.WhenAll(
            DialogBorder.ScaleTo(1, 250, Easing.SpringOut),
            DialogBorder.FadeTo(1, 200, Easing.CubicOut)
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
        _tcs.TrySetResult(true);
    }
}
