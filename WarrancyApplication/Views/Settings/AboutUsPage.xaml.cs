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
        CompanyAddressLabel.Text = _loc["About_CompanyAddress"];
        ValuesTitleLabel.Text = _loc["About_ValuesTitle"];
        Value1Title.Text = _loc["About_Value1Title"];
        Value1Detail.Text = _loc["About_Value1Detail"];
        Value2Title.Text = _loc["About_Value2Title"];
        Value2Detail.Text = _loc["About_Value2Detail"];
        Value3Title.Text = _loc["About_Value3Title"];
        Value3Detail.Text = _loc["About_Value3Detail"];
        TeamTitleLabel.Text = _loc["About_TeamTitle"];
        Team1Name.Text = _loc["About_Team1Name"];
        Team1Role.Text = _loc["About_Team1Role"];
        Team2Name.Text = _loc["About_Team2Name"];
        Team2Role.Text = _loc["About_Team2Role"];
        Team3Name.Text = _loc["About_Team3Name"];
        Team3Role.Text = _loc["About_Team3Role"];
        Team4Name.Text = _loc["About_Team4Name"];
        Team4Role.Text = _loc["About_Team4Role"];
        ContactTitleLabel.Text = _loc["About_ContactTitle"];
        ContactEmailLabel.Text = _loc["About_ContactEmail"];
        ContactCompanyIdLabel.Text = _loc["About_ContactCompanyId"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}