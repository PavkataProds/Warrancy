namespace WarrancyApplication.Views.Templates;

public partial class TemplateAlertModal : ContentPage
{
    public TemplateAlertModal(string title, string message, string okText)
    {
        InitializeComponent();
        TitleLabel.Text   = title;
        MessageLabel.Text = message;
        OkLabel.Text      = okText;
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

    private async void OnOkTapped(object sender, TappedEventArgs e)
    {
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
