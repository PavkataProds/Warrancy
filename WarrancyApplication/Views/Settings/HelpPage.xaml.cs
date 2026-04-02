using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class HelpPage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public HelpPage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        HelpTitleLabel.Text = _loc["Help_HelpSupport"];
        HelpSubtitleLabel.Text = _loc["Help_SubtitleFull"];
        GettingStartedTitle.Text = _loc["Help_GettingStarted"];
        GettingStartedDetail.Text = _loc["Help_GettingStartedDetail"];
        AddWarrantyTitle.Text = _loc["Help_AddWarranty"];
        AddWarrantyDetail.Text = _loc["Help_AddWarrantyDetail"];
        NotificationsTitle.Text = _loc["Help_Notifications"];
        NotificationsDetail.Text = _loc["Help_NotificationsDetail"];
        NotificationsType1.Text = _loc["Help_NotificationsType1"];
        NotificationsType2.Text = _loc["Help_NotificationsType2"];
        NotificationsType3.Text = _loc["Help_NotificationsType3"];
        ScannerTitle.Text = _loc["Help_Scanner"];
        ScannerDetail.Text = _loc["Help_ScannerDetail"];
        CategoriesTitle.Text = _loc["Help_Categories"];
        CategoriesDetail.Text = _loc["Help_CategoriesDetail"];
        ExportTitle.Text = _loc["Help_Export"];
        ExportDetail.Text = _loc["Help_ExportDetail"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}