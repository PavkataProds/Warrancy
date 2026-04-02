using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class TermsOfServicePage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public TermsOfServicePage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        PageTitleLabel.Text = _loc["Terms_Title"];
        PageSubtitleLabel.Text = _loc["Terms_Subtitle"];
        S1Title.Text = _loc["Terms_S1Title"];
        S1Detail.Text = _loc["Terms_S1Detail"];
        S2Title.Text = _loc["Terms_S2Title"];
        S2Detail.Text = _loc["Terms_S2Detail"];
        S3Title.Text = _loc["Terms_S3Title"];
        S3Detail.Text = _loc["Terms_S3Detail"];
        S4Title.Text = _loc["Terms_S4Title"];
        S4Detail.Text = _loc["Terms_S4Detail"];
        S5Title.Text = _loc["Terms_S5Title"];
        S5Detail.Text = _loc["Terms_S5Detail"];
        S6Title.Text = _loc["Terms_S6Title"];
        S6Detail.Text = _loc["Terms_S6Detail"];
        S7Title.Text = _loc["Terms_S7Title"];
        S7Detail.Text = _loc["Terms_S7Detail"];
        S8Title.Text = _loc["Terms_S8Title"];
        S8Detail.Text = _loc["Terms_S8Detail"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
        else
            await Navigation.PopAsync();
    }
}
