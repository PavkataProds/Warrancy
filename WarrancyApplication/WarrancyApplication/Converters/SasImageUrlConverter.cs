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
                    return new StreamImageSource
                    {
                        Stream = async (ct) =>
                        {
                            try
                            {
                                var sasUrl = await ImageUrlResolver.ResolveAsync(imageUrl);
                                using var httpClient = new HttpClient();
                                var bytes = await httpClient.GetByteArrayAsync(sasUrl, ct);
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
    }
}
