using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class PremiumComparisonPage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private readonly SubscriptionApiClient _subscriptionApi = new();
    private bool _purchasing;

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
        if (_purchasing) return;
        _purchasing = true;

        try
        {
            // Default to monthly; you can extend the UI to let the user pick yearly.
            var productId = StoreService.MonthlyProductId;

            System.Diagnostics.Debug.WriteLine($"[PremiumPage] Starting purchase for {productId}...");

            var purchase = await StoreService.PurchaseSubscriptionAsync(productId);
            if (purchase == null)
            {
                // User cancelled or store could not complete the purchase
                System.Diagnostics.Debug.WriteLine("[PremiumPage] Purchase returned null");
                await DisplayAlert(
                    _loc["Premium_ConfirmTitle"],
                    "Purchase was cancelled or could not be completed. " +
                    "Please make sure you are signed in to the App Store and try again.",
                    _loc["Alert_OK"]);
                return;
            }

            // Send receipt to backend for server-side verification
            var (receiptToken, platform) = StoreService.GetReceiptData(purchase);
            if (string.IsNullOrEmpty(receiptToken))
            {
                await DisplayAlert(_loc["Premium_ConfirmTitle"],
                    "Purchase completed but receipt was empty. Please try restoring your purchase.",
                    _loc["Alert_OK"]);
                return;
            }

            var verification = await _subscriptionApi.VerifyPurchaseAsync(productId, receiptToken, platform);
            if (verification is { IsValid: true })
            {
                // Acknowledge / finish the transaction so the store doesn't refund it
                await StoreService.FinalizePurchaseAsync(purchase);

                // Remember that this user has purchased so future syncs work
                StoreService.MarkPurchaseCompleted();

                await DisplayAlert(_loc["Premium_ThankYouTitle"], _loc["Premium_ThankYouMsg"], _loc["Alert_OK"]);
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert(_loc["Premium_ConfirmTitle"],
                    "We could not verify your purchase right now. Please try again or restore your purchase later.",
                    _loc["Alert_OK"]);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] Purchase error: {ex.Message}");
            await DisplayAlert("Error",
                $"Something went wrong during the purchase. Please try again.\n\nDetails: {ex.Message}",
                _loc["Alert_OK"]);
        }
        finally
        {
            _purchasing = false;
        }
    }

    private async void OnRestorePurchaseClicked(object sender, EventArgs e)
    {
        if (_purchasing) return;
        _purchasing = true;

        try
        {
            var purchases = await StoreService.RestorePurchasesAsync();
            var activePurchase = purchases.FirstOrDefault();

            if (activePurchase == null)
            {
                await DisplayAlert(_loc["Premium_RestorePurchase"],
                    "No active subscription found. If you believe this is an error, contact support.",
                    _loc["Alert_OK"]);
                return;
            }

            // Verify the restored purchase with the backend
            var (receiptToken, platform) = StoreService.GetReceiptData(activePurchase);
            if (!string.IsNullOrEmpty(receiptToken))
            {
                var verification = await _subscriptionApi.VerifyPurchaseAsync(
                    activePurchase.ProductId, receiptToken, platform);

                if (verification is { IsValid: true })
                {
                    StoreService.MarkPurchaseCompleted();

                    await DisplayAlert(_loc["Premium_RestorePurchase"],
                        "Your Premium subscription has been restored successfully!",
                        _loc["Alert_OK"]);
                    await Navigation.PopAsync();
                    return;
                }
            }

            await DisplayAlert(_loc["Premium_RestorePurchase"],
                "Could not verify restored purchase. Please contact support.",
                _loc["Alert_OK"]);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] Restore error: {ex.Message}");
            await DisplayAlert("Error", "Something went wrong while restoring. Please try again.", _loc["Alert_OK"]);
        }
        finally
        {
            _purchasing = false;
        }
    }
}
