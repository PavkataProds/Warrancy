using Microsoft.Maui.Graphics;
using System.Globalization;

namespace WarrancyApplication.Converters;

/// <summary>
/// Converts document status strings to gradient start/end colors
/// </summary>
public class StatusToGradientStartConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string status)
            return Color.FromArgb("#64748b"); // Default grey
        
        return status switch
        {
            "Active" => Color.FromArgb("#10b981"),      // Green start
            "Expiring" => Color.FromArgb("#f59e0b"), // Yellow/Orange start
            "Expired" or "Overdue" => Color.FromArgb("#ef4444"),   // Red start
            _ => Color.FromArgb("#64748b") // Default grey
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class StatusToGradientEndConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string status)
            return Color.FromArgb("#475569"); // Default grey
        
        return status switch
        {
            "Active" => Color.FromArgb("#059669"),      // Green end
            "Expiring" => Color.FromArgb("#d97706"), // Yellow/Orange end
            "Expired" or "Overdue" => Color.FromArgb("#dc2626"),   // Red end
            _ => Color.FromArgb("#475569") // Default grey
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
