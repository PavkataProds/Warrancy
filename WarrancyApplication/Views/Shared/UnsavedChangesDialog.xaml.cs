namespace WarrancyApplication.Views.Shared;

public partial class UnsavedChangesDialog : ContentPage
{
    private TaskCompletionSource<bool> _taskCompletionSource;

    public UnsavedChangesDialog()
    {
        InitializeComponent();
        _taskCompletionSource = new TaskCompletionSource<bool>();
    }

    /// <summary>
    /// Shows the dialog and returns true if user wants to save, false if discard
    /// </summary>
    public Task<bool> ShowAsync()
    {
        return _taskCompletionSource.Task;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        // Animate out
        await AnimateOut();
        _taskCompletionSource.TrySetResult(true);
    }

    private async void OnDiscardClicked(object sender, EventArgs e)
    {
        // Animate out
        await AnimateOut();
        _taskCompletionSource.TrySetResult(false);
    }

    private async void OnBackgroundTapped(object sender, EventArgs e)
    {
        // Tapping background is same as discard
        await AnimateOut();
        _taskCompletionSource.TrySetResult(false);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        // Animate in
        DialogBorder.Opacity = 0;
        DialogBorder.Scale = 0.8;
        
        await Task.WhenAll(
            DialogBorder.FadeTo(1, 300, Easing.CubicOut),
            DialogBorder.ScaleTo(1, 300, Easing.CubicOut)
        );
    }

    private async Task AnimateOut()
    {
        await Task.WhenAll(
            DialogBorder.FadeTo(0, 200, Easing.CubicIn),
            DialogBorder.ScaleTo(0.9, 200, Easing.CubicIn)
        );
    }
}
