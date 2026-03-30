# Warrancy — Subscription Logic Documentation

> **Last updated:** June 2025  
> **Scope:** In-App Purchases (iOS App Store · Google Play), backend verification,
> renewal lifecycle, and deployment readiness.

---

## Table of Contents

1. [Overview](#1-overview)
2. [Architecture](#2-architecture)
3. [Subscription Tiers & Feature Limits](#3-subscription-tiers--feature-limits)
4. [Product IDs](#4-product-ids)
5. [Files Changed / Created](#5-files-changed--created)
6. [Full Purchase Flow (step-by-step)](#6-full-purchase-flow-step-by-step)
7. [Auto-Renewal Sync](#7-auto-renewal-sync)
8. [Backend API Reference](#8-backend-api-reference)
9. [Testing Guide](#9-testing-guide)
10. [Platform Setup Checklist](#10-platform-setup-checklist)
11. [TODO — What Still Needs to Be Done](#11-todo--what-still-needs-to-be-done)
12. [Revenue & Payouts](#12-revenue--payouts)

---

## 1. Overview

Warrancy uses **native in-app purchases** (StoreKit on iOS, Google Play Billing on
Android) to sell auto-renewing subscription plans. The purchase is validated by the
backend (`WarrancyBackend`) which then sets the user's subscription tier in the
database. The mobile app reads the tier on every launch and gates premium features
accordingly.

The implementation uses **[Plugin.InAppBilling 8.0.4](https://github.com/jamesmontemagno/InAppBillingPlugin)**
as a cross-platform abstraction over StoreKit and Google Play Billing.

---

## 2. Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                         MAUI App (client)                        │
│                                                                  │
│  SplashScreenPage                                                │
│    └─ StoreService.SyncSubscriptionWithBackendAsync()  ←────────┼─ on every
│                                                                  │  authed launch
│  PremiumComparisonPage                                           │
│    ├─ StoreService.PurchaseSubscriptionAsync()                   │
│    ├─ StoreService.GetReceiptData()                              │
│    ├─ SubscriptionApiClient.VerifyPurchaseAsync()  ──────────┐   │
│    └─ StoreService.FinalizePurchaseAsync()                   │   │
│                                                              │   │
│  ProfileMenuPage                                             │   │
│    └─ SubscriptionApiClient.GetSubscriptionStatusAsync()     │   │
└──────────────────────────────────────────────────────────────┼───┘
                                                               │
                              HTTPS / Bearer token (MSAL)      │
                                                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                   WarrancyBackend (ASP.NET Core)                 │
│                                                                  │
│  GET  api/subscription/status           ← profile page          │
│  POST api/subscription/verify-purchase  ← receipt validation    │
│  POST api/subscription/update           ← admin / direct update │
│  POST api/subscription/apple-notifications ← Apple server push  │
│                                                                  │
│  IUserRepository → Azure SQL (SubscriptionTier, ExpiresAt)      │
└─────────────────────────────────────────────────────────────────┘
                          ▲
                          │  (future) server-to-server verification
                          │
               ┌──────────┴──────────┐
               │  Apple App Store    │  │  Google Play
               │  Server API v2      │  │  Developer API
               └─────────────────────┘  └──────────────
```

---

## 3. Subscription Tiers & Feature Limits

Defined in `WarrancyBackend/User/User.cs` and `UserSubscriptionExtensions.cs`.

| Tier       | Value | Documents | Storage   | AI Scanning | Templates | Ad-Free | Support   |
|------------|-------|-----------|-----------|-------------|-----------|---------|-----------|
| `Free`     | 0     | 5         | 15 MB     | 3 scans     | —         | No      | Standard  |
| `Premium`  | 1     | Unlimited | Unlimited | Unlimited   | Unlimited | Yes     | Priority  |
| `Enterprise` | 2  | Unlimited | Unlimited | Unlimited   | Unlimited | Yes     | Dedicated |

`IsSubscriptionActive` is computed as:
```csharp
Tier != Free && (ExpiresAt == null || ExpiresAt > DateTime.UtcNow)
```

---

## 4. Product IDs

These IDs must match **exactly** in both stores.

| Plan    | Product ID                              | Price  | Period |
|---------|-----------------------------------------|--------|--------|
| Monthly | `com.warrancy.mobile.premium.monthly`   | €3.99  | 1 month |
| Yearly  | `com.warrancy.mobile.premium.yearly`    | €38.99 | 1 year (save 18%) |

Defined as constants in `Services/StoreService.cs`:
```csharp
public const string MonthlyProductId = "com.warrancy.mobile.premium.monthly";
public const string YearlyProductId  = "com.warrancy.mobile.premium.yearly";
```

> ✅ Both products have been created in **App Store Connect**.  
> ⏳ Google Play Console setup is blocked on identity verification.

---

## 5. Files Changed / Created

### MAUI App

| File | Status | What changed |
|------|--------|--------------|
| `Services/StoreService.cs` | **Created** | Full IAP wrapper: connect, purchase, restore, finalize, receipt extraction, background sync, purchase flag |
| `Services/SubscriptionApiClient.cs` | **Modified** | Added `VerifyPurchaseAsync()` and `VerifyPurchaseResponse` DTO |
| `Views/Settings/PremiumComparisonPage.xaml.cs` | **Modified** | Replaced TODO stubs with real purchase + restore flow; user-visible error alerts |
| `Views/Settings/ProfileMenuPage.xaml` | **Modified** | Removed `🧪 DEV ONLY` subscription test button |
| `Views/Settings/ProfileMenuPage.xaml.cs` | **Modified** | Removed `OnSubscriptionTestClicked` handler |
| `Views/SplashScreenPage.xaml.cs` | **Modified** | Added fire-and-forget `SyncSubscriptionWithBackendAsync` call on every authenticated launch |
| `WarrancyApplication.csproj` | **Modified** | Added `Plugin.InAppBilling 8.0.4` to iOS and Android ItemGroups; `StoreKitConfigurationFile` for Debug simulator testing |
| `Platforms/Android/AndroidManifest.xml` | **Modified** | Added `com.android.vending.BILLING` permission |
| `Platforms/iOS/Products.storekit` | **Created** | StoreKit local testing configuration for iOS Simulator |

### Backend (`WarrancyBackend`)

| File | Status | What changed |
|------|--------|--------------|
| `Controllers/SubscriptionController.cs` | **Modified** | Added `POST verify-purchase` stub endpoint + `POST apple-notifications` webhook stub + DTOs |

---

## 6. Full Purchase Flow (step-by-step)

### 6.1 New Purchase

```
User taps "Upgrade to Premium"
  │
  ▼
PremiumComparisonPage.OnUpgradeToPremiumClicked()
  │
  ├─ StoreService.PurchaseSubscriptionAsync("com.warrancy.mobile.premium.monthly")
  │    ├─ billing.ConnectAsync()          — opens billing connection
  │    ├─ billing.PurchaseAsync(id, Subscription)  — shows native payment sheet
  │    │     iOS:  StoreKit payment sheet (Face ID / double side button)
  │    │     Android: Google Play sheet (pending — blocked on Play Console setup)
  │    └─ returns InAppBillingPurchase or throws InvalidOperationException
  │
  ├─ StoreService.GetReceiptData(purchase)
  │    iOS:    returns (purchase.PurchaseToken, "ios")
  │    Android: returns (purchase.PurchaseToken, "android")
  │
  ├─ SubscriptionApiClient.VerifyPurchaseAsync(productId, receiptToken, platform)
  │    └─ POST api/subscription/verify-purchase
  │         Backend sets user.SubscriptionTier = Premium
  │         Backend sets user.SubscriptionExpiresAt = UtcNow + 1 month (or 1 year)
  │         Returns { IsValid: true, SubscriptionTier: "Premium", ExpiresAt: ... }
  │
  ├─ StoreService.FinalizePurchaseAsync(purchase)
  │    iOS:    completes the SKPaymentTransaction (prevents auto-refund)
  │    Android: calls acknowledgePurchase()
  │
  ├─ StoreService.MarkPurchaseCompleted()
  │    Preferences.Set("has_purchased_subscription", true)
  │    (gates the background sync — prevents iOS Apple sign-in prompts for free users)
  │
  └─ Navigation.PopAsync()  — returns to ProfileMenuPage (now shows Premium UI)
```

### 6.2 Restore Purchase

```
User taps "Restore Purchase"
  │
  ▼
PremiumComparisonPage.OnRestorePurchaseClicked()
  │
  ├─ StoreService.RestorePurchasesAsync()
  │    └─ billing.GetPurchasesAsync(Subscription)
  │         Filters: State == Purchased || State == Restored
  │
  ├─ (if active purchase found)
  │    SubscriptionApiClient.VerifyPurchaseAsync(...)
  │    StoreService.MarkPurchaseCompleted()
  │
  └─ Navigation.PopAsync()
```

---

## 7. Auto-Renewal Sync

**Problem solved:** Apple auto-renews subscriptions server-side. Without extra logic,
the backend `SubscriptionExpiresAt` would never be extended after the first month,
causing the user to be incorrectly downgraded to Free.

**Solution:** On every authenticated app launch, `SplashScreenPage` fires and forgets
`StoreService.SyncSubscriptionWithBackendAsync()`. This:

1. Checks `Preferences.Get("has_purchased_subscription", false)` — **skips entirely**
   for free users (prevents the iOS Apple sign-in prompt for non-subscribers)
2. Calls `RestorePurchasesAsync()` to query active store purchases
3. If an active purchase exists, calls `VerifyPurchaseAsync()` which extends
   `ExpiresAt` in the database

```csharp
// SplashScreenPage.InitializeAppAsync() — after token refresh
_ = StoreService.SyncSubscriptionWithBackendAsync(new SubscriptionApiClient());
```

This is non-blocking — it runs in the background and never prevents app startup.

> ⚠️ **Limitation:** The sync only extends `ExpiresAt` when the user opens the app.
> For users who don't open the app for weeks, the backend will show them as expired
> even if their subscription is active. The Apple Server Notifications webhook
> (see §11) is the production-grade fix.

---

## 8. Backend API Reference

Base URL: `https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net`

All endpoints require `Authorization: Bearer <MSAL token>` unless noted.

### `GET api/subscription/status`

Returns the current user's full subscription state.

**Response:**
```json
{
  "subscriptionTier": "Premium",
  "isActive": true,
  "expiresAt": "2025-07-15T10:30:00Z",
  "daysRemaining": 30,
  "isExpiringSoon": false,
  "features": {
    "storageLimitMB": -1,
    "storageUsedBytes": 12345678,
    "storageUsedMB": 11.77,
    "documentLimit": -1,
    "canUseCustomTemplates": true,
    "canUseAdvancedFeatures": true,
    "currentDocumentCount": 42,
    "canUploadMore": true
  }
}
```

---

### `POST api/subscription/verify-purchase`

Verifies a store receipt and activates the subscription.

**Request:**
```json
{
  "productId": "com.warrancy.mobile.premium.monthly",
  "receiptToken": "<PurchaseToken from store>",
  "platform": "ios"
}
```

**Response:**
```json
{
  "isValid": true,
  "subscriptionTier": "Premium",
  "expiresAt": "2025-07-15T10:30:00Z"
}
```

> ⚠️ **Currently a stub** — trusts the client. Logs a warning.
> Real Apple/Google verification must be implemented before App Store submission.

---

### `POST api/subscription/update`

Direct subscription update (for admin use / future Stripe webhooks).

**Request:**
```json
{
  "email": "user@example.com",
  "subscriptionTier": 1,
  "expiresAt": "2026-01-01T00:00:00Z"
}
```

---

### `POST api/subscription/apple-notifications`

Apple App Store Server Notifications V2 webhook. `[AllowAnonymous]` — Apple does
not send a bearer token.

**Registration URL (set in App Store Connect):**
```
Production: https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net/api/subscription/apple-notifications
Sandbox:    https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net/api/subscription/apple-notifications
```

Returns `200 OK`. JWS payload decoding is a stub — see §11.

---

## 9. Testing Guide

### 9.1 iOS Simulator

The iOS Simulator **cannot connect to Apple's live sandbox servers**, so real product
IDs return `InvalidProduct`. Use the StoreKit local configuration instead:

1. The file `Platforms/iOS/Products.storekit` is already created with both products.
2. The `StoreKitConfigurationFile` MSBuild property is set in `WarrancyApplication.csproj`
   for Debug iOS builds — this should wire up automatically.
3. If still getting `InvalidProduct`, enable it manually in Xcode (one-time):
   - Open the generated `.xcodeproj` on your Mac build host
   - **Edit Scheme → Run → Options → StoreKit Configuration → Products.storekit**

### 9.2 Physical iOS Device (Recommended)

1. Connect an iPhone to your Mac build host
2. Change target from simulator to the physical device in Visual Studio
3. On the iPhone: **Settings → App Store → Sandbox Account** — sign in with a
   sandbox tester (create in App Store Connect → Users → Sandbox Testers)
4. Deploy and run — the StoreKit payment sheet will appear with Face ID / double
   side-button as expected

> The physical device path is what Apple recommends and is required for TestFlight.

### 9.3 iOS App Store Connect Sandbox

- Purchases made in sandbox are free
- Subscriptions renew every few minutes (1 month → ~5 minutes in sandbox)
- Use this to test the auto-renewal sync

### 9.4 Android (blocked)

Google Play billing cannot be tested until:
1. Identity verification completes in Google Play Console
2. App is uploaded to Internal Testing track with a signed AAB
3. A test account is added to the Internal Testing license testers

---

## 10. Platform Setup Checklist

### iOS ✅ Ready for TestFlight

| Item | Status |
|------|--------|
| App registered in App Store Connect | ✅ |
| Bundle ID `com.warrancy.mobile` | ✅ |
| Subscription products created with correct IDs | ✅ |
| `Plugin.InAppBilling 8.0.4` added to project | ✅ |
| No special IAP entitlement needed (Apple enables automatically) | ✅ |
| `Entitlements.plist` configured (keychain + APNs) | ✅ |
| Release codesigning: `Apple Distribution` + `Warrancy App Store` | ✅ |
| Team ID: `S2J2N93Z5J` | ✅ |
| StoreKit local config for simulator testing | ✅ |
| Apple Server Notifications URL registered in App Store Connect | ⏳ Register manually |
| Paid apps agreement + bank account in App Store Connect | ⏳ Required before first sale |
| Real receipt verification (App Store Server API v2) | ⏳ Before App Store submission |

### Android ⏳ Blocked on Google Play identity verification

| Item | Status |
|------|--------|
| `com.android.vending.BILLING` manifest permission | ✅ |
| `Plugin.InAppBilling 8.0.4` added to project | ✅ |
| Google Play Console account | ⏳ Identity verification pending |
| App uploaded to Internal Testing | ⏳ |
| Subscription products created | ⏳ |
| Service account for backend verification | ⏳ |

---

## 11. TODO — What Still Needs to Be Done

### 🔴 Required before App Store / Play Store submission

#### 1. Real Apple receipt verification (iOS)

**File:** `WarrancyBackend/Controllers/SubscriptionController.cs` → `VerifyPurchase`

Replace the stub with a call to the **App Store Server API v2**:

1. Go to **App Store Connect → Users & Access → Integrations → In-App Purchase**
2. Create a new key, download the `.p8` private key file
3. Note the **Issuer ID** and **Key ID**
4. Add to `appsettings.json`:
   ```json
   "AppleAppStore": {
     "IssuerId": "your-issuer-id",
     "KeyId": "your-key-id",
     "PrivateKeyPath": "/secrets/AuthKey_XXXXXX.p8",
     "BundleId": "com.warrancy.mobile"
   }
   ```
5. Implement the verification call:
   ```
   POST https://api.storekit.itunes.apple.com/inApps/v2/transactions/{transactionId}
   Authorization: Bearer <signed JWT using .p8 key>
   ```
6. Verify `expiresDate > UtcNow` and `environment` matches

#### 2. Real Google Play receipt verification (Android)

**File:** `WarrancyBackend/Controllers/SubscriptionController.cs` → `VerifyPurchase`

1. Create a **Google Cloud service account** in Google Play Console →
   Setup → API access
2. Download the service account JSON key
3. Add NuGet: `Google.Apis.AndroidPublisher.v3`
4. Add to `appsettings.json`:
   ```json
   "GooglePlay": {
     "PackageName": "com.warrancy.mobile",
     "ServiceAccountJsonPath": "/secrets/google-play-service-account.json"
   }
   ```
5. Implement:
   ```csharp
   var service = new AndroidPublisherService(...);
   var result = await service.Purchases.Subscriptionsv2
       .Get(packageName, purchaseToken).ExecuteAsync();
   // Check result.LineItems[0].ExpiryTime and result.SubscriptionState
   ```

#### 3. Apple Server Notifications — JWS decoding

**File:** `WarrancyBackend/Controllers/SubscriptionController.cs` → `AppleServerNotification`

Replace the stub with real JWS verification. Steps documented in the controller's
TODO comment. NuGet to add: `Microsoft.IdentityModel.JsonWebTokens`.

Events to handle:

| `notificationType` | Action |
|--------------------|--------|
| `DID_RENEW` | Extend `ExpiresAt` |
| `EXPIRED` | Set `SubscriptionTier = Free` |
| `REFUND` | Consider revoking access |
| `DID_FAIL_TO_RENEW` | Log; optionally notify user |

Requires storing `originalTransactionId` on the user record (add a column to the
`Users` table) so you can look up users from Apple's push events.

#### 4. Store `originalTransactionId` on the user record

**Files:** `WarrancyBackend/User/User.cs`, a new EF Core migration

```csharp
// Add to User entity:
public string? AppleOriginalTransactionId { get; set; }
public string? GoogleOriginalOrderId { get; set; }
```

Save these in `VerifyPurchase` on first purchase so the Apple webhook can find
the user in step 3 above.

---

### 🟡 Required before going public (nice-to-have for TestFlight)

#### 5. Register Apple Server Notifications URL

In **App Store Connect → Your App → App Information → App Store Server Notifications**:
- Production URL: `https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net/api/subscription/apple-notifications`
- Sandbox URL: same (or a separate slot)

#### 6. Paid apps agreement + bank account

In **App Store Connect → Agreements, Tax, and Banking**:
- Sign the paid apps agreement
- Add a bank account (IBAN + SWIFT/BIC for EU)
- Submit tax form (W-8BEN for non-US)

This is required before any IAP can go live. Apple pays monthly via wire transfer
(~45 days after the sale month). Apple takes 15% (Small Business Program, < $1M/year)
or 30% otherwise. Same structure applies to Google Play.

#### 7. Yearly plan UI in PremiumComparisonPage

Currently `OnUpgradeToPremiumClicked` hardcodes `MonthlyProductId`. Add a plan
selector (Monthly / Yearly toggle) so users can choose the yearly plan.

```csharp
// Replace:
var productId = StoreService.MonthlyProductId;

// With user selection:
var productId = _selectedPlan == Plan.Yearly
    ? StoreService.YearlyProductId
    : StoreService.MonthlyProductId;
```

#### 8. "Cancel Subscription" — deep link to store

iOS and Android do not allow apps to cancel subscriptions programmatically.
Instead, open the store's subscription management page:

```csharp
// iOS:
await Launcher.OpenAsync("https://apps.apple.com/account/subscriptions");

// Android:
await Launcher.OpenAsync(
    $"https://play.google.com/store/account/subscriptions?sku={StoreService.MonthlyProductId}&package=com.warrancy.mobile");
```

Replace the `(Coming Soon)` alert in `ProfileMenuPage.OnSubscriptionClicked`.

---

### 🟢 Polish / future

#### 9. Show real price from the store on the PremiumComparisonPage

The price is currently hardcoded as `€3.99`. Fetch it at runtime:

```csharp
var products = await StoreService.GetProductsAsync();
var monthly = products?.FirstOrDefault(p => p.ProductId == StoreService.MonthlyProductId);
// monthly.LocalizedPrice  →  e.g. "€3.99" in user's locale
```

This ensures the correct local currency and price as set in App Store Connect.

#### 10. Google Play Console full setup

When identity verification clears:
1. Create app in Play Console
2. Generate a keystore, build a signed `.aab`, upload to Internal Testing
3. Create subscription products with the exact product IDs
4. Add internal testers
5. Implement `VerifyPurchase` Google branch (see item 2 above)

---

## 12. Revenue & Payouts

| Store | Cut (standard) | Cut (small business) | Payout method | Payout schedule |
|-------|---------------|----------------------|---------------|-----------------|
| Apple App Store | 30% | 15% (< $1M/year) | Bank wire (IBAN) | Monthly, ~45 days after month-end |
| Google Play | 30% | 15% (< $1M/year) | Bank wire (IBAN) | Monthly, ~15th of following month |

You receive the net amount (price minus cut) directly to your linked bank account.
Cards are **not** supported — must be a bank account that accepts international wire
transfers.
