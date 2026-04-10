using System.Threading.Tasks;

namespace WarrancyApplication.Views.Shared;

public partial class SignOutConfirmDialog : ContentPage
{
    private TaskCompletionSource<bool> _taskCompletionSource;

    public SignOutConfirmDialog()
    {
        InitializeComponent();
        _taskCompletionSource = new TaskCompletionSource<bool>();
    }

    /// <summary>
    /// Shows the dialog and waits for user response
    /// </summary>
    public async Task<bool> ShowAsync()
    {
        _taskCompletionSource = new TaskCompletionSource<bool>();

        await AnimateDialogIn();

        var result = await _taskCompletionSource.Task;

        return result;
    }

    private async Task AnimateDialogIn()
    {
        DialogBorder.Opacity = 0;
        DialogBorder.Scale = 0.88;

        await Task.WhenAll(
            DialogBorder.FadeTo(1, 260, Easing.CubicIn),
            DialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );
    }

    private async Task AnimateDialogOut()
    {
        await Task.WhenAll(
            DialogBorder.FadeTo(0, 220, Easing.CubicIn),
            DialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
    }

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
        await AnimateDialogOut();
        _taskCompletionSource.TrySetResult(true);
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await AnimateDialogOut();
        _taskCompletionSource.TrySetResult(false);
    }
}
