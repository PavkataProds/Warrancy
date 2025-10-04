using System.Globalization;

namespace WarrancyApplication.Converters
{
    public class ProgressColorConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values?.Length > 0 && values[0] is double progress)
            {
                // Red when close to expiry (>90%), Yellow when >70%, Green otherwise
                if (progress >= 0.9)
                    return Colors.Red;
                if (progress >= 0.7)
                    return Colors.Orange;
                return Colors.Green;
            }

            return Colors.Blue; // Default color
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}