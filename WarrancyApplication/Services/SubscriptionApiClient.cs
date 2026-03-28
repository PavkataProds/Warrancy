using System;
using System.Diagnostics;
using System.Text.Json;
using System.Net.Http;
using System.Net;

namespace WarrancyApplication.Services;

public class SubscriptionApiClient : BaseApiClient
{
    public SubscriptionApiClient() : base()
    {
    }

    public async Task<SubscriptionStatus?> GetSubscriptionStatusAsync()
    {
        try
        {
            Debug.WriteLine("[SubscriptionAPI] Getting subscription status...");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync("api/subscription/status");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var status = JsonSerializer.Deserialize<SubscriptionStatus>(responseContent, _jsonOptions);
                Debug.WriteLine($"[SubscriptionAPI] Status retrieved: {status?.SubscriptionTier}");
                return status;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[SubscriptionAPI] Authentication required");
                await HandleUnauthorizedAsync();
                return null;
            }
            else
            {
                Debug.WriteLine($"[SubscriptionAPI] Error: {response.StatusCode}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SubscriptionAPI] Exception: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> UpdateSubscriptionAsync(string email, string tier, DateTime? expiresAt)
    {
        try
        {
            Debug.WriteLine($"[SubscriptionAPI] Updating subscription for {email} to {tier}");
            await EnsureAuthenticatedAsync();

            var request = new
            {
                email = email,
                subscriptionTier = tier,
                expiresAt = expiresAt,
                stripeCustomerId = (string?)null,
                stripeSubscriptionId = (string?)null
            };

            var json = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _client.PostAsync("api/subscription/update", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[SubscriptionAPI] Subscription updated successfully");
                return true;
            }
            else
            {
                Debug.WriteLine($"[SubscriptionAPI] Update failed: {response.StatusCode} - {responseContent}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SubscriptionAPI] Exception: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Sends the store receipt/token to the backend for server-side
    /// verification with Google Play or the App Store.
    /// Returns true when the backend confirms the subscription is active.
    /// </summary>
    public async Task<VerifyPurchaseResponse?> VerifyPurchaseAsync(string productId, string receiptToken, string platform)
    {
        try
        {
            Debug.WriteLine($"[SubscriptionAPI] Verifying purchase — product: {productId}, platform: {platform}");
            await EnsureAuthenticatedAsync();

            var request = new
            {
                productId,
                receiptToken,
                platform
            };

            var json = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _client.PostAsync("api/subscription/verify-purchase", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<VerifyPurchaseResponse>(responseContent, _jsonOptions);
                Debug.WriteLine($"[SubscriptionAPI] Verification result: valid={result?.IsValid}, tier={result?.SubscriptionTier}");
                return result;
            }
            else
            {
                Debug.WriteLine($"[SubscriptionAPI] Verification failed: {response.StatusCode} - {responseContent}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SubscriptionAPI] VerifyPurchaseAsync exception: {ex.Message}");
            return null;
        }
    }
}

public class VerifyPurchaseResponse
{
    public bool IsValid { get; set; }
    public string? SubscriptionTier { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class SubscriptionStatus
{
    public required string SubscriptionTier { get; set; }
    public bool IsActive { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int? DaysRemaining { get; set; }
    public bool IsExpiringSoon { get; set; }
    public required SubscriptionFeatures Features { get; set; }
}

public class SubscriptionFeatures
{
    public int StorageLimitMB { get; set; }
    public long StorageUsedBytes { get; set; }
    public double StorageUsedMB { get; set; }
    public int DocumentLimit { get; set; }
    public bool CanUseCustomTemplates { get; set; }
    public bool CanUseAdvancedFeatures { get; set; }
    public int CurrentDocumentCount { get; set; }
    public bool CanUploadMore { get; set; }
}
