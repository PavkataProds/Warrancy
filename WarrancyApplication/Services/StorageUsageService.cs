using System.Diagnostics;

namespace WarrancyApplication.Services;

/// <summary>
/// Provides cached access to the user's storage usage from the backend.
/// The backend tracks actual bytes stored per user; this service caches the result
/// on the client to avoid redundant API calls within a session.
/// </summary>
public class StorageUsageService
{
    private readonly SubscriptionApiClient _subscriptionApi = new();
    private double _cachedUsedMB;
    private int _cachedLimitMB;
    private DateTime _lastFetched = DateTime.MinValue;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Get current storage usage (MB) and limit (MB) from backend.
    /// Uses a 5-minute client-side cache to reduce API calls.
    /// </summary>
    public async Task<(double UsedMB, int LimitMB)> GetStorageUsageAsync(bool forceRefresh = false)
    {
        if (!forceRefresh && DateTime.UtcNow - _lastFetched < CacheDuration)
        {
            return (_cachedUsedMB, _cachedLimitMB);
        }

        try
        {
            var status = await _subscriptionApi.GetSubscriptionStatusAsync();
            if (status?.Features != null)
            {
                _cachedUsedMB = status.Features.StorageUsedMB;
                _cachedLimitMB = status.Features.StorageLimitMB;
                _lastFetched = DateTime.UtcNow;

                Debug.WriteLine($"[StorageUsage] Fetched: {_cachedUsedMB:F2} MB / {_cachedLimitMB} MB");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[StorageUsage] Error fetching storage usage: {ex.Message}");
        }

        return (_cachedUsedMB, _cachedLimitMB);
    }

    /// <summary>
    /// Invalidate the cache so the next call fetches fresh data.
    /// Call this after uploading or deleting files.
    /// </summary>
    public void InvalidateCache()
    {
        _lastFetched = DateTime.MinValue;
    }

    /// <summary>
    /// Get storage usage as a ratio (0.0 to 1.0). Returns 0 for unlimited plans.
    /// </summary>
    public async Task<double> GetUsageRatioAsync(bool forceRefresh = false)
    {
        var (usedMB, limitMB) = await GetStorageUsageAsync(forceRefresh);
        if (limitMB <= 0) return 0; // Unlimited or unknown
        return Math.Min(usedMB / limitMB, 1.0);
    }
}
