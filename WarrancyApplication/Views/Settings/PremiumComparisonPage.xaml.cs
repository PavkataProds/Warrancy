using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class PremiumComparisonPage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public PremiumComparisonPage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        TitleLabel.Text = _loc["Premium_Title"];
        FreePlanNameLabel.Text = _loc["Premium_FreePlan"];
        FreePerMonthLabel.Text = _loc["Premium_FreePerMonth"];
        FreeYearlyLabel.Text = _loc["Premium_FreeYearly"];
        PremiumPlanNameLabel.Text = _loc["Premium_PremiumPlan"];
        PremiumPerMonthLabel.Text = _loc["Premium_FreePerMonth"];
        PremiumYearlyLabel.Text = _loc["Premium_PremiumYearly"];
        TableFeatureLabel.Text = _loc["Premium_TableFeature"];
        TableFreeLabel.Text = _loc["Premium_TableFree"];
        TablePremiumLabel.Text = _loc["Premium_TablePremium"];
        RowDocumentsLabel.Text = _loc["Premium_RowDocuments"];
        RowStorageLabel.Text = _loc["Premium_RowStorage"];
        RowAIScanLabel.Text = _loc["Premium_RowAIScan"];
        RowTemplatesLabel.Text = _loc["Premium_RowTemplates"];
        RowAdFreeLabel.Text = _loc["Premium_RowAdFree"];
        RowSupportLabel.Text = _loc["Premium_RowSupport"];
        CTALabel.Text = _loc["Premium_CTA"];
        RestorePurchaseLabel.Text = _loc["Premium_RestorePurchase"];
        TermsLabel.Text = _loc["Premium_Terms"];
        PrivacyLabel.Text = _loc["Premium_Privacy"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnUpgradeToPremiumClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert(
            _loc["Premium_ConfirmTitle"],
            _loc["Premium_ConfirmMsg"],
            _loc["Premium_ConfirmSubscribe"],
            _loc["Alert_Cancel"]);

        if (confirm)
        {
            // TODO: Integrate with actual payment/subscription service
            await DisplayAlert(_loc["Premium_ThankYouTitle"], _loc["Premium_ThankYouMsg"], _loc["Alert_OK"]);
            await Navigation.PopAsync();
        }
    }

    private async void OnRestorePurchaseClicked(object sender, EventArgs e)
    {
        await DisplayAlert(_loc["Premium_RestorePurchase"], _loc["Premium_RestoreMsg"], _loc["Alert_OK"]);
    }
}
