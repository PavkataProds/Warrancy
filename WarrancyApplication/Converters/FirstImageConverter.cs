using System.Globalization;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models.Types;

namespace WarrancyApplication.Converters
{
    public class FirstImageConverter : IValueConverter
    {
        private static readonly HttpClient _sharedClient = new HttpClient();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is List<DocumentElement> elements)
            {
                var firstImage = elements.OfType<ImageElement>().FirstOrDefault();
                if (firstImage != null && !string.IsNullOrEmpty(firstImage.ImageUrl))
                {
                    try
                    {
                        // Check if it's a local file path
                        if (File.Exists(firstImage.ImageUrl))
                        {
                            return ImageSource.FromFile(firstImage.ImageUrl);
                        }
                        // Blob storage URLs need a SAS token — use StreamImageSource for async resolution
                        else if (ImageUrlResolver.NeedsSasToken(firstImage.ImageUrl))
                        {
                            return new StreamImageSource
                            {
                                Stream = async (ct) =>
                                {
                                    try
                                    {
                                        var sasUrl = await ImageUrlResolver.ResolveAsync(firstImage.ImageUrl);
                                                    var bytes = await _sharedClient.GetByteArrayAsync(sasUrl, ct);
                                                    return new MemoryStream(bytes);
                                    }
                                    catch (Exception ex)
                                    {
                                        System.Diagnostics.Debug.WriteLine($"[FirstImageConverter] SAS stream error: {ex.Message}");
                                        return Stream.Null;
                                    }
                                }
                            };
                        }
                        // Check if it's a valid URL (non-blob)
                        else if (Uri.TryCreate(firstImage.ImageUrl, UriKind.Absolute, out var uri) && 
                                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                        {
                            return ImageSource.FromUri(uri);
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error loading image: {ex.Message}");
                    }
                }
            }

            // Return null - icons are now handled by DocumentIconTemplates in XAML
            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}