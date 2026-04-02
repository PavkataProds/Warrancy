using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class AboutUsPage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public AboutUsPage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        AboutTitleLabel.Text = _loc["About_AboutUs"];
        AboutSubtitleLabel.Text = _loc["About_Subtitle"];
        AppNameLabel.Text = _loc["About_AppName"];
        VersionLabel.Text = _loc["About_VersionFull"];
        AppDescLabel.Text = _loc["About_AppDescription"];
        MissionTitleLabel.Text = _loc["About_MissionTitle"];
        MissionDetailLabel.Text = _loc["About_MissionDetail"];
        CompanyInfoLabel.Text = _loc["About_CompanyInfo"];
        CompanyInfoDetail.Text = _loc["About_CompanyInfoDetail"];
        ValuesTitleLabel.Text = _loc["About_ValuesTitle"];
        Value1Title.Text = _loc["About_Value1Title"];
        Value1Detail.Text = _loc["About_Value1Detail"];
        Value2Title.Text = _loc["About_Value2Title"];
        Value2Detail.Text = _loc["About_Value2Detail"];
        Value3Title.Text = _loc["About_Value3Title"];
        Value3Detail.Text = _loc["About_Value3Detail"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}