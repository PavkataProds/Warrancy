using Microsoft.Maui.ApplicationModel;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Auth;

public partial class TosAcceptanceModal : ContentPage
{
    private const string TermsUrlEn = "https://www.warrancy.com/terms?lang=en";
    private const string TermsUrlBg = "https://www.warrancy.com/terms?lang=bg";
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public bool WasAccepted { get; private set; }

    public TosAcceptanceModal()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
        Loaded += OnPageLoaded;
    }

    private void ApplyLocalization()
    {
        TitleLabel.Text = _loc["Auth_TosTitle"];
        MessageLabel.Text = _loc["Auth_TosMessage"];
        TermsLinkLabel.Text = _loc["Auth_TosReadTermsLink"];
        AcceptButtonLabel.Text = _loc["Auth_TosAccept"];
        DeclineButtonLabel.Text = _loc["Auth_TosDecline"];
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

    private async void OnReadTermsTapped(object sender, TappedEventArgs e)
    {
        var url = _loc.CurrentLanguage == "bg" ? TermsUrlBg : TermsUrlEn;
        await Launcher.OpenAsync(new Uri(url));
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

    protected override void OnDisappearing()
    {
        _loc.LanguageChanged -= ApplyLocalization;
        base.OnDisappearing();
    }
}
