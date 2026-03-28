using System.Diagnostics;
using Plugin.InAppBilling;

namespace WarrancyApplication.Services;

/// <summary>
/// Cross-platform in-app purchase service wrapping Plugin.InAppBilling.
/// Handles purchasing subscriptions and restoring previous purchases on
/// both Google Play (Android) and the App Store (iOS).
/// </summary>
public static class StoreService
{
    // ──────────────────────────────────────────────────────────
    //  TODO: Replace these product IDs with the ones you create
    //        in Google Play Console and App Store Connect.
    // ──────────────────────────────────────────────────────────
    public const string MonthlyProductId  = "com.warrancy.mobile.premium.monthly";
    public const string YearlyProductId   = "com.warrancy.mobile.premium.yearly";

    /// <summary>Preferences key that indicates the user has made at least one purchase.</summary>
    private const string HasPurchasedKey = "has_purchased_subscription";

    /// <summary>
    /// Mark that the user has successfully purchased or restored a subscription.
    /// This prevents the splash-screen sync from triggering an Apple sign-in
    /// prompt for users who have never purchased anything.
    /// </summary>
    public static void MarkPurchaseCompleted()
    {
        Preferences.Set(HasPurchasedKey, true);
    }

    /// <summary>
    /// Returns true if the user has previously completed a purchase.
    /// </summary>
    public static bool HasPreviousPurchase => Preferences.Get(HasPurchasedKey, false);

    /// <summary>
    /// Fetches store product metadata (localised price, title, etc.)
    /// for the subscription products.
    /// Returns null if the store cannot be reached.
    /// </summary>
    public static async Task<IEnumerable<InAppBillingProduct>?> GetProductsAsync()
    {
        try
        {
            var billing = CrossInAppBilling.Current;
            var connected = await billing.ConnectAsync();
            if (!connected)
            {
                Debug.WriteLine("[StoreService] Could not connect to billing service");
                return null;
            }

            var products = await billing.GetProductInfoAsync(
                ItemType.Subscription,
                new[] { MonthlyProductId, YearlyProductId });

            return products;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[StoreService] GetProductsAsync error: {ex.Message}");
            return null;
        }
        finally
        {
            await CrossInAppBilling.Current.DisconnectAsync();
        }
    }

    /// <summary>
    /// Initiates a subscription purchase through the native store UI.
    /// Returns the <see cref="InAppBillingPurchase"/> on success, or null
    /// if the user cancelled or the purchase failed.
    /// </summary>
    public static async Task<InAppBillingPurchase?> PurchaseSubscriptionAsync(string productId)
    {
        try
        {
            var billing = CrossInAppBilling.Current;

            Debug.WriteLine($"[StoreService] Connecting to billing for product: {productId}...");
            var connected = await billing.ConnectAsync();
            if (!connected)
            {
                Debug.WriteLine("[StoreService] Could not connect to billing service");
                throw new InvalidOperationException(
                    "Could not connect to the App Store. Please check your internet connection and ensure you are signed in to the App Store.");
            }

            Debug.WriteLine("[StoreService] Connected. Starting PurchaseAsync...");
            var purchase = await billing.PurchaseAsync(
                productId,
                ItemType.Subscription);

            if (purchase != null)
            {
                Debug.WriteLine($"[StoreService] Purchase succeeded — product: {purchase.ProductId}, state: {purchase.State}");
            }
            else
            {
                Debug.WriteLine("[StoreService] Purchase returned null (user cancelled or not completed)");
            }

            return purchase;
        }
        catch (InAppBillingPurchaseException pex)
        {
            Debug.WriteLine($"[StoreService] Purchase exception: {pex.PurchaseError} — {pex.Message}");
            throw new InvalidOperationException(
                $"Store error: {pex.PurchaseError}. {pex.Message}", pex);
        }
        finally
        {
            await CrossInAppBilling.Current.DisconnectAsync();
        }
    }

    /// <summary>
    /// Restores previously purchased subscriptions from the store.
    /// Returns the list of active subscription purchases, or an empty
    /// collection when nothing is found.
    /// </summary>
    public static async Task<IEnumerable<InAppBillingPurchase>> RestorePurchasesAsync()
    {
        try
        {
            var billing = CrossInAppBilling.Current;
            var connected = await billing.ConnectAsync();
            if (!connected)
            {
                Debug.WriteLine("[StoreService] Could not connect to billing service");
                return Enumerable.Empty<InAppBillingPurchase>();
            }

            var purchases = await billing.GetPurchasesAsync(ItemType.Subscription);
            var active = purchases?
                .Where(p => p.State == PurchaseState.Purchased || p.State == PurchaseState.Restored)
                .ToList() ?? new List<InAppBillingPurchase>();

            Debug.WriteLine($"[StoreService] Restored {active.Count} active subscription(s)");
            return active;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[StoreService] RestorePurchasesAsync error: {ex.Message}");
            return Enumerable.Empty<InAppBillingPurchase>();
        }
        finally
        {
            await CrossInAppBilling.Current.DisconnectAsync();
        }
    }

    /// <summary>
    /// After a successful purchase, acknowledge/finish the transaction
    /// so the store does not refund it automatically.
    /// Call this AFTER your backend has verified the receipt.
    /// </summary>
    public static async Task<bool> FinalizePurchaseAsync(InAppBillingPurchase purchase)
    {
        try
        {
            var billing = CrossInAppBilling.Current;
            var connected = await billing.ConnectAsync();
            if (!connected) return false;

            // On Android this calls acknowledgePurchase(); on iOS it completes the SKPaymentTransaction.
            await billing.FinalizePurchaseAsync(new[] { purchase.TransactionIdentifier });
            Debug.WriteLine($"[StoreService] Purchase finalized: {purchase.TransactionIdentifier}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[StoreService] FinalizePurchaseAsync error: {ex.Message}");
            return false;
        }
        finally
        {
            await CrossInAppBilling.Current.DisconnectAsync();
        }
    }

    /// <summary>
    /// Returns the platform-specific receipt / purchase token that must
    /// be sent to the backend for server-side verification.
    /// </summary>
    public static (string? receiptToken, string platform) GetReceiptData(InAppBillingPurchase purchase)
    {
        string platform;
#if ANDROID
        platform = "android";
#elif IOS
        platform = "ios";
#else
        platform = "unknown";
#endif
        // On Android this is the purchaseToken; on iOS it is the appStoreReceipt.
        return (purchase.PurchaseToken, platform);
    }

    /// <summary>
    /// Silently syncs the store's active subscription state with the backend.
    /// Call this on every authenticated app launch so that auto-renewals,
    /// cancellations, and billing-retry recoveries are reflected in the
    /// backend database without the user having to manually restore.
    /// This method never throws — all errors are swallowed and logged.
    /// </summary>
    public static async Task SyncSubscriptionWithBackendAsync(SubscriptionApiClient apiClient)
    {
        try
        {
            // Only attempt store sync if the user has previously purchased.
            // On iOS, GetPurchasesAsync triggers a StoreKit sign-in prompt which
            // we must avoid for users who have never subscribed.
            if (!HasPreviousPurchase)
            {
                Debug.WriteLine("[StoreService] Sync skipped — no previous purchase recorded");
                return;
            }

            Debug.WriteLine("[StoreService] Starting background subscription sync...");

            var purchases = await RestorePurchasesAsync();
            var activePurchase = purchases.FirstOrDefault();

            if (activePurchase == null)
            {
                Debug.WriteLine("[StoreService] Sync: no active store purchase found");
                return;
            }

            var (receiptToken, platform) = GetReceiptData(activePurchase);
            if (string.IsNullOrEmpty(receiptToken))
            {
                Debug.WriteLine("[StoreService] Sync: receipt token was empty");
                return;
            }

            // Re-verify with the backend. This extends ExpiresAt after each
            // auto-renewal so the backend DB never goes stale.
            var result = await apiClient.VerifyPurchaseAsync(
                activePurchase.ProductId, receiptToken, platform);

            Debug.WriteLine(
                $"[StoreService] Sync complete — valid={result?.IsValid}, " +
                $"tier={result?.SubscriptionTier}, expires={result?.ExpiresAt:O}");
        }
        catch (Exception ex)
        {
            // Never crash the app over a background sync failure.
            Debug.WriteLine($"[StoreService] SyncSubscriptionWithBackendAsync error: {ex.Message}");
        }
    }
}
