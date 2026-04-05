using System.Collections.Concurrent;
using System.Globalization;
using WarrancyApplication.Helpers;

namespace WarrancyApplication.Converters
{
    /// <summary>
    /// Converts an image URL string to an ImageSource, transparently resolving
    /// SAS tokens for private Azure Blob Storage URLs.
    /// </summary>
    public class SasImageUrlConverter : IValueConverter
    {
        private static readonly HttpClient _sharedClient = new HttpClient();
        // In-memory byte cache: prevents re-download within the same app session.
        private static readonly ConcurrentDictionary<string, byte[]> _imageCache = new();

        /// <summary>
        /// Returns a deterministic file path inside FileSystem.CacheDirectory for a given URL.
        /// The file persists across sessions so images load from disk after the first download.
        /// </summary>
        private static string GetCacheFilePath(string url)
        {
            var hash = System.Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(
                    System.Text.Encoding.UTF8.GetBytes(url)))[..24];
            return Path.Combine(FileSystem.CacheDirectory, $"sas_{hash}.cache");
        }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string imageUrl || string.IsNullOrWhiteSpace(imageUrl))
                return null;

            try
            {
                // Local file
                if (File.Exists(imageUrl))
                    return ImageSource.FromFile(imageUrl);

                // Blob storage URL — needs SAS token for private storage
                if (ImageUrlResolver.NeedsSasToken(imageUrl))
                {
                    // Already downloaded to disk this session or a previous one → instant load, no decode flash
                    var filePath = GetCacheFilePath(imageUrl);
                    if (File.Exists(filePath))
                        return ImageSource.FromFile(filePath);

                    return new StreamImageSource
                    {
                        Stream = async (ct) =>
                        {
                            try
                            {
                                // Hit if a parallel binding already downloaded this URL
                                if (_imageCache.TryGetValue(imageUrl, out var cached))
                                    return new MemoryStream(cached);

                                var sasUrl = await ImageUrlResolver.ResolveAsync(imageUrl);
                                var bytes = await _sharedClient.GetByteArrayAsync(sasUrl, ct);
                                _imageCache[imageUrl] = bytes;

                                // Persist to disk so future Convert() calls return ImageSource.FromFile instantly
                                _ = File.WriteAllBytesAsync(filePath, bytes, CancellationToken.None);

                                return new MemoryStream(bytes);
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"[SasImageUrlConverter] Stream error for {imageUrl}: {ex.Message}");
                                return Stream.Null;
                            }
                        }
                    };
                }

                // Regular URL — load directly
                if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    return ImageSource.FromUri(uri);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SasImageUrlConverter] Convert error: {ex.Message}");
            }

            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Pre-downloads all SAS image URLs into the disk + memory cache in parallel.
        /// Call this after repositories are loaded (e.g. splash screen) so every
        /// subsequent Convert() call returns ImageSource.FromFile() instantly.
        /// Non-SAS and already-cached URLs are silently skipped.
        /// </summary>
        public static Task PrewarmAsync(IEnumerable<string?> urls)
        {
            var uncached = urls
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u!)
                .Where(u => ImageUrlResolver.NeedsSasToken(u))
                .Where(u => !File.Exists(GetCacheFilePath(u)) && !_imageCache.ContainsKey(u))
                .Distinct()
                .ToList();

            if (uncached.Count == 0)
                return Task.CompletedTask;

            System.Diagnostics.Debug.WriteLine($"[SasImageUrlConverter] Pre-warming {uncached.Count} image(s)...");

            // Cap concurrent downloads so we don't saturate the network on first launch
            var semaphore = new SemaphoreSlim(4, 4);

            var tasks = uncached.Select(async url =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var filePath = GetCacheFilePath(url);

                    // A parallel task may have finished this URL while we were waiting
                    if (File.Exists(filePath) || _imageCache.ContainsKey(url))
                        return;

                    var sasUrl = await ImageUrlResolver.ResolveAsync(url);
                    var bytes = await _sharedClient.GetByteArrayAsync(sasUrl);
                    _imageCache[url] = bytes;
                    await File.WriteAllBytesAsync(filePath, bytes);

                    System.Diagnostics.Debug.WriteLine($"[SasImageUrlConverter] Pre-warmed: ...{url[Math.Max(0, url.Length - 30)..]}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[SasImageUrlConverter] Prewarm error: {ex.Message}");
                }
                finally
                {
                    semaphore.Release();
                }
            });

            return Task.WhenAll(tasks);
        }
    }
}
