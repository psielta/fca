using System.Globalization;
using FCA_MauiApp.Models.Enums;

namespace FCA_MauiApp.Converters;

/// <summary>
/// Converts a TodoPriority value to a color for UI display.
/// Critical=#DC2626 (Red), High=#EA580C (Orange), Medium=#CA8A04 (Yellow), Low=#16A34A (Green), None=#6B7280 (Gray)
/// </summary>
public class PriorityToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is TodoPriority priority)
        {
            return priority switch
            {
                TodoPriority.Critical => Color.FromArgb("#DC2626"),
                TodoPriority.High => Color.FromArgb("#EA580C"),
                TodoPriority.Medium => Color.FromArgb("#CA8A04"),
                TodoPriority.Low => Color.FromArgb("#16A34A"),
                _ => Color.FromArgb("#6B7280")
            };
        }
        return Color.FromArgb("#6B7280");
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
