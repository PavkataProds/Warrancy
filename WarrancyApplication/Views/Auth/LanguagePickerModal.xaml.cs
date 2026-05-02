namespace WarrancyApplication.Views.Auth;

public partial class LanguagePickerModal : ContentPage
{
    public string ChosenLanguageCode { get; private set; } = "en";

    public LanguagePickerModal()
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

    private async void OnEnglishTapped(object sender, TappedEventArgs e)
    {
        ChosenLanguageCode = "en";
        await CloseWithAnimation();
    }

    private async void OnBulgarianTapped(object sender, TappedEventArgs e)
    {
        ChosenLanguageCode = "bg";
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
