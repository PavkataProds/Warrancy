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
            "Active" => Color.FromArgb("#34d399"),      // Emerald-400
            "Expiring" => Color.FromArgb("#fb923c"), // Orange-400
            "Expired" or "Overdue" => Color.FromArgb("#f87171"),   // Red-400
            _ => Color.FromArgb("#94a3b8") // Slate-400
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
            "Active" => Color.FromArgb("#059669"),      // Emerald-600
            "Expiring" => Color.FromArgb("#ea580c"), // Orange-600
            "Expired" or "Overdue" => Color.FromArgb("#dc2626"),   // Red-600
            _ => Color.FromArgb("#475569") // Slate-600
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
