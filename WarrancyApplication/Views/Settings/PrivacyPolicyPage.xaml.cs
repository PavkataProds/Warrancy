using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class PrivacyPolicyPage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public PrivacyPolicyPage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        PageTitleLabel.Text = _loc["Privacy_Title"];
        PageSubtitleLabel.Text = _loc["Privacy_Subtitle"];
        IntroTitle.Text = _loc["Privacy_IntroTitle"];
        IntroDetail.Text = _loc["Privacy_IntroDetail"];
        DataTitle.Text = _loc["Privacy_DataTitle"];
        DataDetail.Text = _loc["Privacy_DataDetail"];
        UseTitle.Text = _loc["Privacy_UseTitle"];
        UseDetail.Text = _loc["Privacy_UseDetail"];
        ShareTitle.Text = _loc["Privacy_ShareTitle"];
        ShareDetail.Text = _loc["Privacy_ShareDetail"];
        SecurityTitle.Text = _loc["Privacy_SecurityTitle"];
        SecurityDetail.Text = _loc["Privacy_SecurityDetail"];
        RightsTitle.Text = _loc["Privacy_RightsTitle"];
        RightsDetail.Text = _loc["Privacy_RightsDetail"];
        ChildrenTitle.Text = _loc["Privacy_ChildrenTitle"];
        ChildrenDetail.Text = _loc["Privacy_ChildrenDetail"];
        PContactTitle.Text = _loc["Privacy_ContactTitle"];
        PContactDetail.Text = _loc["Privacy_ContactDetail"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
        else
            await Navigation.PopAsync();
    }
}
