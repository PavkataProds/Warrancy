namespace WarrancyApplication.Views.Auth;

public partial class TosAcceptanceModal : ContentPage
{
    public bool WasAccepted { get; private set; }

    public TosAcceptanceModal()
    {
        InitializeComponent();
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

    private async void OnAcceptTapped(object sender, TappedEventArgs e)
    {
        WasAccepted = true;
        await CloseWithAnimation();
    }

    private async void OnDeclineTapped(object sender, TappedEventArgs e)
    {
        WasAccepted = false;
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
