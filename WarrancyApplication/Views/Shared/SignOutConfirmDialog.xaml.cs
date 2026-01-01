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
        // Reset the task completion source for reuse
        _taskCompletionSource = new TaskCompletionSource<bool>();

        // Animate the dialog in
        await AnimateDialogIn();

        // Wait for user interaction
        var result = await _taskCompletionSource.Task;

        return result;
    }

    private async Task AnimateDialogIn()
    {
        DialogBorder.Scale = 0.8;
        DialogBorder.Opacity = 0;

        await Task.WhenAll(
            DialogBorder.ScaleTo(1, 250, Easing.CubicOut),
            DialogBorder.FadeTo(1, 200, Easing.CubicOut)
        );
    }

    private async Task AnimateDialogOut()
    {
        await Task.WhenAll(
            DialogBorder.ScaleTo(0.9, 150, Easing.CubicIn),
            DialogBorder.FadeTo(0, 150, Easing.CubicIn)
        );
    }

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
        await AnimateDialogOut();
        _taskCompletionSource.SetResult(true);
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await AnimateDialogOut();
        _taskCompletionSource.SetResult(false);
    }
}
