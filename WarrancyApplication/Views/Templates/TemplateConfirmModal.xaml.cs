namespace WarrancyApplication.Views.Templates;

public partial class TemplateConfirmModal : ContentPage
{
    public bool WasConfirmed { get; private set; } = false;

    public TemplateConfirmModal(string title, string message, string confirmText, string cancelText)
    {
        InitializeComponent();
        TitleLabel.Text   = title;
        MessageLabel.Text = message;
        ConfirmLabel.Text = confirmText;
        CancelLabel.Text  = cancelText;
        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (DialogBorder == null) return;
        DialogBorder.Opacity = 0;
        DialogBorder.Scale = 0.88;
        await Task.WhenAll(
            DialogBorder.FadeTo(1, 260, Easing.CubicIn),
            DialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );
    }

    private async void OnConfirmTapped(object sender, TappedEventArgs e)
    {
        WasConfirmed = true;
        await CloseWithAnimation();
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        WasConfirmed = false;
        await CloseWithAnimation();
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        WasConfirmed = false;
        await CloseWithAnimation();
    }

    private async Task CloseWithAnimation()
    {
        if (DialogBorder != null)
        {
            await Task.WhenAll(
                DialogBorder.FadeTo(0, 220, Easing.CubicIn),
                DialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
            );
        }
        await Navigation.PopModalAsync(false);
    }
}
