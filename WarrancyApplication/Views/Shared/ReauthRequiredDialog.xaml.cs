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
