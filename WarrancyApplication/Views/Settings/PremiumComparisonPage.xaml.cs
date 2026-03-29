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
        DevTestButtons.IsVisible = true;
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

            MonthlyButton.IsVisible = !isPremium;
            YearlyButton.IsVisible = !isPremium;
            RestoreRow.IsVisible = !isPremium;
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
        CTAMonthlyLabel.Text = _loc["Premium_CTA_Monthly"] ?? "Premium Monthly \u2014 3.99\u20ac/month";
        CTAYearlyLabel.Text = _loc["Premium_CTA_Yearly"] ?? "Premium Yearly \u2014 38.99\u20ac/year (save 18%)";
        RestorePurchaseLabel.Text = _loc["Premium_RestorePurchase"];
        TermsLabel.Text = _loc["Premium_Terms"];
        PrivacyLabel.Text = _loc["Premium_Privacy"];
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnUpgradeMonthlyClicked(object sender, EventArgs e)
        => await PurchaseAsync(StoreService.MonthlyProductId);

    private async void OnUpgradeYearlyClicked(object sender, EventArgs e)
        => await PurchaseAsync(StoreService.YearlyProductId);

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

    private async void OnDevGrantPremiumClicked(object sender, EventArgs e)
    {
        try
        {
            var confirm = await DisplayAlert(
                "Grant Premium",
                "This will set your account to Premium for 1 month via the backend (bypasses App Store). For testing only.",
                "Grant", "Cancel");
            if (!confirm) return;

            var authService = AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "User not authenticated", _loc["Alert_OK"]);
                return;
            }

            var userClient = new UserApiClient();
            var userInfo = await userClient.GetUserByIdAsync(userId.Value);
            if (userInfo == null)
            {
                await DisplayAlert("Error", "Could not retrieve user information", _loc["Alert_OK"]);
                return;
            }

            var expiresAt = DateTime.UtcNow.AddMonths(1);
            var success = await _subscriptionApi.UpdateSubscriptionAsync(userInfo.Email, "Premium", expiresAt);

            if (success) await RefreshSubscriptionStateAsync();

            await DisplayAlert(
                success ? "Success" : "Error",
                success ? $"Premium granted until {expiresAt:MMM dd, yyyy}" : "Failed to grant Premium",
                _loc["Alert_OK"]);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] DevGrant error: {ex.Message}");
            await DisplayAlert("Error", ex.Message, _loc["Alert_OK"]);
        }
    }

    private async void OnDevRemoveSubscriptionClicked(object sender, EventArgs e)
    {
        try
        {
            var confirm = await DisplayAlert(
                "Remove Subscription",
                "This will downgrade your account to Free via the backend (bypasses App Store). For testing only.",
                "Remove", "Cancel");
            if (!confirm) return;

            var authService = AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "User not authenticated", _loc["Alert_OK"]);
                return;
            }

            var userClient = new UserApiClient();
            var userInfo = await userClient.GetUserByIdAsync(userId.Value);
            if (userInfo == null)
            {
                await DisplayAlert("Error", "Could not retrieve user information", _loc["Alert_OK"]);
                return;
            }

            var success = await _subscriptionApi.UpdateSubscriptionAsync(userInfo.Email, "Free", null);

            if (success) await RefreshSubscriptionStateAsync();

            await DisplayAlert(
                success ? "Success" : "Error",
                success ? "Subscription removed. You are now on the Free tier." : "Failed to remove subscription",
                _loc["Alert_OK"]);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] DevRemove error: {ex.Message}");
            await DisplayAlert("Error", ex.Message, _loc["Alert_OK"]);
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
            await DisplayAlert("Manage Subscription", "Please manage your subscription through the App Store or Google Play.", _loc["Alert_OK"]);
#endif
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PremiumPage] ManageSub error: {ex.Message}");
            await DisplayAlert("Error", "Could not open subscription management.", _loc["Alert_OK"]);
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
