using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Tasks;
using WarrancyApplication.Services;

namespace WarrancyApplication.Helpers
{
    /// <summary>
    /// Resolves raw blob storage URLs to temporary SAS URLs for private storage accounts.
    /// Caches SAS URLs to avoid redundant backend calls (cache expires before the SAS token).
    /// </summary>
    public static class ImageUrlResolver
    {
        private static readonly ConcurrentDictionary<string, (string sasUrl, DateTime expiresAt)> _cache = new();
        private static readonly TimeSpan CacheMargin = TimeSpan.FromMinutes(5);
        private const int DefaultExpiryMinutes = 60;

        /// <summary>
        /// Returns true if the URL points to Azure Blob Storage and needs a SAS token.
        /// </summary>
        public static bool NeedsSasToken(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            return url.Contains("blob.core.windows.net", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Resolves a blob URL to a SAS URL via the backend. Returns the original URL if
        /// it is not a blob URL or if SAS resolution fails.
        /// </summary>
        public static async Task<string> ResolveAsync(string url, IBlobStorageService? blobService = null)
        {
            if (string.IsNullOrWhiteSpace(url)) return url;

            // Not a blob URL — return as-is
            if (!NeedsSasToken(url)) return url;

            // Check cache
            if (_cache.TryGetValue(url, out var cached) && cached.expiresAt > DateTime.UtcNow)
            {
                return cached.sasUrl;
            }

            try
            {
                blobService ??= new BlobStorageService();
                var sasUrl = await blobService.GetSasUrlAsync(url, DefaultExpiryMinutes);

                if (!string.IsNullOrEmpty(sasUrl))
                {
                    var expiresAt = DateTime.UtcNow.AddMinutes(DefaultExpiryMinutes).Subtract(CacheMargin);
                    _cache[url] = (sasUrl, expiresAt);
                    return sasUrl;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ImageUrlResolver] Failed to resolve SAS URL for {url}: {ex.Message}");
            }

            // Fallback to raw URL (will fail on private storage, but better than nothing)
            return url;
        }

        /// <summary>
        /// Resolves a blob URL and returns an ImageSource ready for display.
        /// </summary>
        public static async Task<ImageSource?> ResolveImageSourceAsync(string? imageUrl, IBlobStorageService? blobService = null)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return null;

            // Local file
            if (File.Exists(imageUrl))
                return ImageSource.FromFile(imageUrl);

            // Resolve SAS URL for blob storage URLs
            var resolvedUrl = await ResolveAsync(imageUrl, blobService);

            if (Uri.TryCreate(resolvedUrl, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return ImageSource.FromUri(uri);
            }

            return null;
        }

        /// <summary>
        /// Clears all cached SAS URLs.
        /// </summary>
        public static void ClearCache()
        {
            _cache.Clear();
        }
    }
}
