using System.Globalization;

namespace WarrancyApplication.Converters
{
    /// <summary>
    /// Converts a string to a boolean value.
    /// Returns true if the string is not null or empty/whitespace, false otherwise.
    /// </summary>
    public class StringToBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is string str)
            {
                return !string.IsNullOrWhiteSpace(str);
            }
            return value != null;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
