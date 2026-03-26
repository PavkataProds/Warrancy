using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class LanguageRegionPage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public LanguageRegionPage()
    {
        InitializeComponent();
        UpdateSelection();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private void OnEnglishClicked(object sender, EventArgs e)
    {
        _loc.SetLanguage("en");
        UpdateSelection();
    }

    private void OnBulgarianClicked(object sender, EventArgs e)
    {
        _loc.SetLanguage("bg");
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        bool isBg = _loc.CurrentLanguage == "bg";

        EnglishCheck.IsVisible = !isBg;
        BulgarianCheck.IsVisible = isBg;

        // Active card styling
        EnglishCard.Stroke = new SolidColorBrush(
            isBg ? Color.FromArgb("#2d1f5e") : Color.FromArgb("#6366f1"));
        EnglishCard.BackgroundColor = isBg ? Color.FromArgb("#150e2b") : Color.FromArgb("#1e1b4b");

        BulgarianCard.Stroke = new SolidColorBrush(
            isBg ? Color.FromArgb("#6366f1") : Color.FromArgb("#2d1f5e"));
        BulgarianCard.BackgroundColor = isBg ? Color.FromArgb("#1e1b4b") : Color.FromArgb("#150e2b");

        // Update labels with localized text
        PageTitle.Text = _loc["Language_Title"];
        PageSubtitle.Text = _loc["Language_Subtitle"];
        RestartHint.Text = _loc["Language_RestartHint"];
    }
}
