using System.Diagnostics;
using Microsoft.Identity.Client;

namespace WarrancyApplication.Services;

/// <summary>
/// Persists the MSAL token cache to the file system so that refresh tokens
/// survive app restarts. Without this, the in-memory cache is lost when the
/// process is killed by the OS, forcing users to re-authenticate interactively.
/// </summary>
public static class TokenCacheHelper
{
    private static readonly string CacheFilePath = Path.Combine(
        FileSystem.AppDataDirectory, "msal_token_cache.bin");

    private static readonly object _fileLock = new();

    /// <summary>
    /// Registers the before/after access callbacks on the given token cache.
    /// Call this immediately after <see cref="PublicClientApplicationBuilder.Build"/>.
    /// </summary>
    public static void EnableSerialization(ITokenCache tokenCache)
    {
        tokenCache.SetBeforeAccess(BeforeAccessNotification);
        tokenCache.SetAfterAccess(AfterAccessNotification);
        Debug.WriteLine($"[TokenCacheHelper] Cache serialization enabled. Path: {CacheFilePath}");
    }

    /// <summary>
    /// Deletes the persisted cache file (used during sign-out).
    /// </summary>
    public static void Clear()
    {
        try
        {
            lock (_fileLock)
            {
                if (File.Exists(CacheFilePath))
                {
                    File.Delete(CacheFilePath);
                    Debug.WriteLine("[TokenCacheHelper] Cache file deleted");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TokenCacheHelper] Error deleting cache file: {ex.Message}");
        }
    }

    private static void BeforeAccessNotification(TokenCacheNotificationArgs args)
    {
        try
        {
            lock (_fileLock)
            {
                if (File.Exists(CacheFilePath))
                {
                    var data = File.ReadAllBytes(CacheFilePath);
                    args.TokenCache.DeserializeMsalV3(data);
                    Debug.WriteLine($"[TokenCacheHelper] Cache deserialized ({data.Length} bytes)");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TokenCacheHelper] Error reading cache: {ex.Message}");
        }
    }

    private static void AfterAccessNotification(TokenCacheNotificationArgs args)
    {
        if (!args.HasStateChanged) return;

        try
        {
            lock (_fileLock)
            {
                var data = args.TokenCache.SerializeMsalV3();
                File.WriteAllBytes(CacheFilePath, data);
                Debug.WriteLine($"[TokenCacheHelper] Cache serialized ({data.Length} bytes)");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TokenCacheHelper] Error writing cache: {ex.Message}");
        }
    }
}
