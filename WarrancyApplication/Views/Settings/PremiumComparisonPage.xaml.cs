using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class PremiumComparisonPage : ContentPage
{
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private readonly SubscriptionApiClient _subscriptionApi = new();
    private bool _purchasing;
    private readonly bool _viewOnly;

    public PremiumComparisonPage(bool viewOnly = false)
    {
        InitializeComponent();
        _viewOnly = viewOnly;
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshSubscriptionStateAsync();
    }

    private async Task RefreshSubscriptionStateAsync()
    {
        try
        {
            var status = await _subscriptionApi.GetSubscriptionStatusAsync();
            var isPremium = status is { SubscriptionTier: "Premium", IsActive: true };

            UpgradeButton.IsVisible = !isPremium && !_viewOnly;
            RestoreRow.IsVisible = !isPremium && !_viewOnly;
            ActiveSubSection.IsVisible = isPremium;

            if (isPremium && status != null)
            {
                ActiveSubExpiresLabel.Text = status.ExpiresAt.HasValue
                    ? $"Expires {status.ExpiresAt.Value:MMM dd, yyyy} ({status.DaysRemaining} days remaining)"
                    : "Active subscription";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] Status check error: {ex.Message}");
        }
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
        CTAUpgradeLabel.Text = _loc["Premium_CTA"];
        RestorePurchaseLabel.Text = _loc["Premium_RestorePurchase"];
        TermsLabel.Text = _loc["Premium_Terms"];
        PrivacyLabel.Text = _loc["Premium_Privacy"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnUpgradeClicked(object sender, EventArgs e)
    {
        var choice = await DisplayActionSheet(
            _loc["Premium_ChoosePlan"],
            _loc["Premium_Cancel"],
            null,
            _loc["Premium_Monthly"],
            _loc["Premium_Yearly"]);

        if (choice == _loc["Premium_Monthly"])
            await PurchaseAsync(StoreService.MonthlyProductId);
        else if (choice == _loc["Premium_Yearly"])
            await PurchaseAsync(StoreService.YearlyProductId);
    }

    private async Task PurchaseAsync(string productId)
    {
        if (_purchasing) return;
        _purchasing = true;

        try
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] Starting purchase for {productId}...");

            var purchase = await StoreService.PurchaseSubscriptionAsync(productId);
            if (purchase == null)
            {
                // User cancelled or store could not complete the purchase
                System.Diagnostics.Debug.WriteLine("[PremiumPage] Purchase returned null");
                await DisplayAlert(
                    _loc["Premium_ConfirmTitle"],
                    _loc["Premium_PurchaseCancelled"],
                    _loc["Alert_OK"]);
                return;
            }

            // Send receipt to backend for server-side verification
            var (receiptToken, platform) = StoreService.GetReceiptData(purchase);
            if (string.IsNullOrEmpty(receiptToken))
            {
                await DisplayAlert(_loc["Premium_ConfirmTitle"],
                    _loc["Premium_ReceiptEmpty"],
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
                    _loc["Premium_VerifyFailed"],
                    _loc["Alert_OK"]);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] Purchase error: {ex.Message}");
            await DisplayAlert(_loc["Premium_Error"],
                _loc["Premium_PurchaseError"],
                _loc["Alert_OK"]);
        }
        finally
        {
            _purchasing = false;
        }
    }

    private async void OnManageSubscriptionClicked(object sender, EventArgs e)
    {
        try
        {
#if IOS || MACCATALYST
            await Launcher.OpenAsync(new Uri("https://apps.apple.com/account/subscriptions"));
#elif ANDROID
            await Launcher.OpenAsync(new Uri("https://play.google.com/store/account/subscriptions"));
#else
            await DisplayAlert(_loc["Profile_Subscription"], _loc["Premium_ManageSubMsg"], _loc["Alert_OK"]);
#endif
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] ManageSub error: {ex.Message}");
            await DisplayAlert(_loc["Premium_Error"], _loc["Premium_ManageSubError"], _loc["Alert_OK"]);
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
                    _loc["Premium_NoActiveSub"],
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
                        _loc["Premium_RestoreSuccess"],
                        _loc["Alert_OK"]);
                    await Navigation.PopAsync();
                    return;
                }
            }

            await DisplayAlert(_loc["Premium_RestorePurchase"],
                _loc["Premium_RestoreVerifyFailed"],
                _loc["Alert_OK"]);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] Restore error: {ex.Message}");
            await DisplayAlert(_loc["Premium_Error"], _loc["Premium_RestoreError"], _loc["Alert_OK"]);
        }
        finally
        {
            _purchasing = false;
        }
    }
}
