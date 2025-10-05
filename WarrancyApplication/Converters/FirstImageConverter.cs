using System.Globalization;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Models.Types;

namespace WarrancyApplication.Converters
{
    public class FirstImageConverter : IValueConverter
    {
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
                        // Check if it's a valid URL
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
            
            // Return default image instead of null
            return ImageSource.FromFile("electronics.png");
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}